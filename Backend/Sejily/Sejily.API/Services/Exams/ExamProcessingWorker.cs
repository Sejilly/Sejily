using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Sejily.API.Data;
using Sejily.API.Models.Enums;
using Sejily.API.Models.Enums.AuditLog;
using Sejily.API.Models.Enums.F7Request;
using Sejily.API.Services.Audit;
using Sejily.API.Services.Exams.Ai;
using Sejily.API.Services.Interfaces;
using Sejily.API.Settings;
using Sejily.API.Models.Entities;

namespace Sejily.API.Services.Exams;

/// <summary>
/// The durable, scan-based extraction orchestrator (Spec 7). Every ScanIntervalSeconds
/// the worker picks up to BatchSize files with VerificationStatus = Verified and
/// ProcessingStatus in { NotStarted, Processing }, and works up to MaxParallel of them.
/// The in-memory in-flight set only prevents double work inside one process; the
/// database is the truth, and every transition is a single atomic update guarded by
/// the expected current status. A crash anywhere is recovered by the next scan.
///
/// Privacy: the AI service receives the PDF bytes under a neutral name and no patient
/// identity; the logs carry ids and codes only - never OCR text, raw JSON or keys.
/// </summary>
public class ExamProcessingWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IOptions<ExamProcessingOptions> _options;
    private readonly IOptions<AiServiceOptions> _aiOptions;
    private readonly ILogger<ExamProcessingWorker> _logger;
    private readonly TimeProvider _clock;
    private readonly HashSet<int> _inFlight = new();

    public ExamProcessingWorker(
        IServiceScopeFactory scopeFactory,
        IOptions<ExamProcessingOptions> options,
        IOptions<AiServiceOptions> aiOptions,
        ILogger<ExamProcessingWorker> logger,
        TimeProvider? clock = null)
    {
        _scopeFactory = scopeFactory;
        _options = options;
        _aiOptions = aiOptions;
        _logger = logger;
        _clock = clock ?? TimeProvider.System;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Spec 6.1: without a configured AI service the worker does not start work,
        // logs one warning, and the API keeps running.
        if (!_aiOptions.Value.IsConfigured)
        {
            _logger.LogWarning(
                "AI service is not configured (AiService:BaseUrl / AiService:ApiKey missing or not https); exam extraction will not run.");
            return;
        }

        using var timer = new PeriodicTimer(
            TimeSpan.FromSeconds(Math.Max(1, _options.Value.ScanIntervalSeconds)));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await ScanAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                // One bad scan must not kill the worker.
                _logger.LogError(ex, "Exam processing scan failed; waiting for the next scan.");
            }
        }
    }

    private async Task ScanAsync(CancellationToken stoppingToken)
    {
        var candidateIds = new List<int>();
        using (var scope = _scopeFactory.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<SejilyDbContext>();
            candidateIds = await db.ExamFiles
                .AsNoTracking()
                .Where(f => f.VerificationStatus == ExamVerificationStatus.Verified
                            && (f.ProcessingStatus == ExamProcessingStatus.NotStarted
                                || f.ProcessingStatus == ExamProcessingStatus.Processing))
                .OrderBy(f => f.Id)
                .Take(_options.Value.BatchSize)
                .Select(f => f.Id)
                .ToListAsync(stoppingToken);
        }

        var candidates = candidateIds
            .Where(id =>
            {
                lock (_inFlight)
                {
                    if (_inFlight.Contains(id))
                    {
                        return false;
                    }

                    _inFlight.Add(id);
                    return true;
                }
            })
            .ToList();

        if (candidates.Count == 0)
        {
            return;
        }

        try
        {
            await Parallel.ForEachAsync(candidates,
                new ParallelOptions
                {
                    MaxDegreeOfParallelism = Math.Max(1, _options.Value.MaxParallel),
                    CancellationToken = stoppingToken
                },
                async (id, token) =>
                {
                    try
                    {
                        await ProcessFileAsync(id, token);
                    }
                    finally
                    {
                        lock (_inFlight)
                        {
                            _inFlight.Remove(id);
                        }
                    }
                });
        }
        finally
        {
            // A cancelled pass must not leave ids stuck in the in-flight set.
            lock (_inFlight)
            {
                foreach (var id in candidates)
                {
                    _inFlight.Remove(id);
                }
            }
        }
    }

    // One file, through the state machine of Spec 7, including its retries.
    private async Task ProcessFileAsync(int examFileId, CancellationToken stoppingToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var services = scope.ServiceProvider;
        var db = services.GetRequiredService<SejilyDbContext>();
        var client = services.GetRequiredService<IAiExtractionClient>();
        var storage = services.GetRequiredService<IExamFileStorageService>();
        var audit = services.GetRequiredService<IExamAuditWriter>();
        var clock = services.GetRequiredService<TimeProvider>();

        ExamFile? file;
        // ---- step 1: claim (NotStarted -> Processing); steps 2 and 3 with the retry loop of step 6 ----
        while (true)
        {
            stoppingToken.ThrowIfCancellationRequested();

            file = await LoadFileAsync(db, examFileId, stoppingToken);
            if (file is null)
            {
                return;
            }

            if (file.ProcessingStatus == ExamProcessingStatus.NotStarted)
            {
                var claimRequestId = Guid.NewGuid();
                var claimed = await db.ExamFiles
                    .Where(f => f.Id == examFileId
                                && f.ProcessingStatus == ExamProcessingStatus.NotStarted)
                    .ExecuteUpdateAsync(u => u
                        .SetProperty(f => f.ProcessingStatus, ExamProcessingStatus.Processing)
                        .SetProperty(f => f.ProcessingAttemptCount, 1)
                        .SetProperty(f => f.AiRequestId, claimRequestId)
                        .SetProperty(f => f.AiJobId, (string?)null), stoppingToken);
                if (claimed == 0)
                {
                    return; // someone else took it between the scan and the claim
                }

                audit.Add(
                    AuditAction.ExamProcessingStarted,
                    examFileId,
                    file.Submission.PatientId,
                    file.Submission.WorkplaceId);
                await db.SaveChangesAsync(stoppingToken);

                continue; // reload and go to the submit step
            }

            if (file.ProcessingStatus != ExamProcessingStatus.Processing)
            {
                return; // a terminal status was set elsewhere; stop
            }

            var attemptCount = Math.Max(1, file.ProcessingAttemptCount);
            var requestId = file.AiRequestId ?? Guid.NewGuid();

            string? jobId = file.AiJobId;
            if (jobId is null)
            {
                // ---- step 2: submit (a repeat of the same request id returns the same job) ----
                byte[] pdfBytes;
                try
                {
                    pdfBytes = await storage.ReadFileAsync(file.FileRef, stoppingToken);
                }
                catch (Exception ex) when (ex is IOException or FileNotFoundException
                                           or DirectoryNotFoundException or UnauthorizedAccessException)
                {
                    _logger.LogError(ex, "Exam file {ExamFileId}: the stored PDF cannot be read.", examFileId);
                    await HandleFailedAttemptAsync(db, audit, examFileId, file.Submission.PatientId,
                        attemptCount, "STORAGE_READ_FAILED", retryable: false, requestId,
                        rawJson: null, stoppingToken);
                    return;
                }

                var reportTypeHint = file.Submission.ReportType == ExamReportType.Radiology
                    ? "radiology"
                    : "laboratory";

                AiStartResponse start;
                try
                {
                    start = await client.StartExtractionAsync(
                        pdfBytes, requestId, reportTypeHint, file.ExamName,
                        file.BodyPartEntered, stoppingToken);
                }
                catch (AiClientException ex)
                {
                    _logger.LogWarning("Exam file {ExamFileId}: submit failed with {Code}.",
                        examFileId, ex.Code);
                    var done = await HandleFailedAttemptAsync(db, audit, examFileId,
                        file.Submission.PatientId, attemptCount, ex.Code, ex.Retryable,
                        requestId, rawJson: null, stoppingToken,
                        transient: IsBusyStatus(ex.StatusCode), retryAfter: ex.RetryAfter);
                    if (done)
                    {
                        return;
                    }

                    continue; // retry with a fresh attempt
                }
                catch (Exception ex) when (ex is HttpRequestException
                                           || (ex is OperationCanceledException && !stoppingToken.IsCancellationRequested))
                {
                    var networkCode = (ex is OperationCanceledException) ? "TIMEOUT" : "NETWORK_ERROR";
                    _logger.LogWarning("Exam file {ExamFileId}: submit failed with {Code}.",
                        examFileId, networkCode);
                    var done = await HandleFailedAttemptAsync(db, audit, examFileId,
                        file.Submission.PatientId, attemptCount, networkCode, retryable: true,
                        requestId, rawJson: null, stoppingToken,
                        transient: ex is HttpRequestException);
                    if (done)
                    {
                        return;
                    }

                    continue;
                }

                // Save the job id, guarded by the expected status and request id
                // (a crash between the POST and this save is safe: the next scan
                // resubmits with the saved request id and gets the same job).
                var saved = await db.ExamFiles
                    .Where(f => f.Id == examFileId
                                && f.ProcessingStatus == ExamProcessingStatus.Processing
                                && f.AiRequestId == requestId)
                    .ExecuteUpdateAsync(u => u
                        .SetProperty(f => f.AiJobId, start.JobId), stoppingToken);
                if (saved == 0)
                {
                    return;
                }

                jobId = start.JobId;
            }

            // ---- step 3: poll until terminal or the attempt window ends ----
            var deadline = clock.GetUtcNow() + TimeSpan.FromSeconds(_options.Value.AttemptTimeoutSeconds);
            string? lastRawJson = null;
            while (true)
            {
                stoppingToken.ThrowIfCancellationRequested();

                (AiPollResponse Response, string RawJson) poll;
                try
                {
                    poll = await client.PollAsync(jobId, stoppingToken);
                }
                catch (AiClientException ex) when (ex.Code == "JOB_NOT_FOUND")
                {
                    // The job was lost (e.g. an AI restart): a failed attempt, retried
                    // with a new request id (OD-1).
                    _logger.LogWarning("Exam file {ExamFileId}: poll returned JOB_NOT_FOUND.",
                        examFileId);
                    var done = await HandleFailedAttemptAsync(db, audit, examFileId,
                        file.Submission.PatientId, attemptCount, "JOB_NOT_FOUND", retryable: true,
                        requestId, rawJson: lastRawJson, stoppingToken,
                        transient: true);
                    if (done)
                    {
                        return;
                    }

                    break; // next attempt loop iteration resubmits
                }
                catch (AiClientException ex)
                {
                    _logger.LogWarning("Exam file {ExamFileId}: poll failed with {Code}.",
                        examFileId, ex.Code);
                    var done = await HandleFailedAttemptAsync(db, audit, examFileId,
                        file.Submission.PatientId, attemptCount, ex.Code, ex.Retryable,
                        requestId, rawJson: lastRawJson, stoppingToken,
                        transient: IsBusyStatus(ex.StatusCode), retryAfter: ex.RetryAfter);
                    if (done)
                    {
                        return;
                    }

                    break;
                }
                catch (Exception ex) when (ex is HttpRequestException
                                           || (ex is OperationCanceledException && !stoppingToken.IsCancellationRequested))
                {
                    var networkCode = (ex is OperationCanceledException) ? "TIMEOUT" : "NETWORK_ERROR";
                    _logger.LogWarning("Exam file {ExamFileId}: poll failed with {Code}.",
                        examFileId, networkCode);
                    var done = await HandleFailedAttemptAsync(db, audit, examFileId,
                        file.Submission.PatientId, attemptCount, networkCode, retryable: true,
                        requestId, rawJson: lastRawJson, stoppingToken,
                        transient: ex is HttpRequestException);
                    if (done)
                    {
                        return;
                    }

                    break;
                }

                lastRawJson = poll.RawJson;
                var status = poll.Response.Status?.ToLowerInvariant();

                if (status == "processing")
                {
                    if (clock.GetUtcNow() >= deadline)
                    {
                        // The attempt window ended: a failed attempt (retryable).
                        var done = await HandleFailedAttemptAsync(db, audit, examFileId,
                            file.Submission.PatientId, attemptCount, "TIMEOUT", retryable: true,
                            requestId, rawJson: lastRawJson, stoppingToken);
                        if (done)
                        {
                            return;
                        }

                        break;
                    }

                    await Task.Delay(
                        TimeSpan.FromSeconds(Math.Max(1, _options.Value.PollIntervalSeconds)),
                        stoppingToken);
                    continue;
                }

                if (status == "success")
                {
                    if (TryValidate(poll.Response, file.Submission.ReportType, out var invalidReason))
                    {
                        await PersistSuccessAsync(db, audit, clock, examFileId, file,
                            poll.Response, lastRawJson, stoppingToken);
                    }
                    else
                    {
                        // An unclear body is a failed attempt (OD-7b: never truncate).
                        _logger.LogWarning("Exam file {ExamFileId}: invalid success body ({Reason}).",
                            examFileId, invalidReason);
                        var done = await HandleFailedAttemptAsync(db, audit, examFileId,
                            file.Submission.PatientId, attemptCount, "INVALID_RESPONSE", retryable: true,
                            requestId, rawJson: lastRawJson, stoppingToken);
                        if (done)
                        {
                            return;
                        }

                        break;
                    }

                    return;
                }

                if (status == "low_confidence")
                {
                    await PersistLowConfidenceAsync(db, audit, clock, examFileId, file,
                        poll.Response, lastRawJson, stoppingToken);
                    return;
                }

                if (status == "failed")
                {
                    var error = poll.Response.Error;
                    var code = error?.Code ?? "FAILED";
                    var retryable = error?.Retryable ?? false;
                    _logger.LogWarning("Exam file {ExamFileId}: extraction failed with {Code}.",
                        examFileId, code);
                    var done = await HandleFailedAttemptAsync(db, audit, examFileId,
                        file.Submission.PatientId, attemptCount, code, retryable,
                        requestId, rawJson: lastRawJson, stoppingToken);
                    if (done)
                    {
                        return;
                    }

                    break; // next attempt loop iteration resubmits
                }

                // An unknown status: an unclear body, a failed attempt.
                var unknownDone = await HandleFailedAttemptAsync(db, audit, examFileId,
                    file.Submission.PatientId, attemptCount, "INVALID_RESPONSE", retryable: true,
                    requestId, rawJson: lastRawJson, stoppingToken);
                if (unknownDone)
                {
                    return;
                }

                break;
            }
        }
    }

    private static Task<ExamFile?> LoadFileAsync(
        SejilyDbContext db, int examFileId, CancellationToken ct) =>
        db.ExamFiles
            .AsNoTracking()
            .Include(f => f.Submission)
            .SingleOrDefaultAsync(f => f.Id == examFileId, ct);

    // ---- step 4 / step 5 persistence ----

    private async Task PersistSuccessAsync(
        SejilyDbContext db, IExamAuditWriter audit, TimeProvider clock,
        int examFileId, ExamFile file, AiPollResponse response,
        string rawJson, CancellationToken ct)
    {
        var submission = file.Submission;
        var now = clock.GetUtcNow().UtcDateTime;
        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        // Values hoisted out of the expression tree: null propagating operators,
        // 'is' patterns and calls with optional arguments are illegal in trees.
        var extractionMethod = response.Document?.ExtractionMethod;
        var documentLanguage = response.Document?.Language;
        var pageCount = response.Document?.Pages;
        var qualityScore = response.Document?.QualityScore;
        var reportDate = ParseReportDate(response.Report?.ReportDate);
        var warningsJson = response.Warnings is { Count: > 0 }
            ? JsonSerializer.Serialize(response.Warnings)
            : null;

        var updated = await db.ExamFiles
            .Where(f => f.Id == examFileId && f.ProcessingStatus == ExamProcessingStatus.Processing)
            .ExecuteUpdateAsync(u => u
                .SetProperty(f => f.ProcessingStatus, ExamProcessingStatus.Success)
                .SetProperty(f => f.ProcessedAt, now)
                .SetProperty(f => f.Explainable, response.Explainable)
                .SetProperty(f => f.ExtractionMethod, extractionMethod)
                .SetProperty(f => f.DocumentLanguage, documentLanguage)
                .SetProperty(f => f.PageCount, pageCount)
                .SetProperty(f => f.QualityScore, qualityScore)
                .SetProperty(f => f.ReportDate, reportDate)
                .SetProperty(f => f.DictionaryVersion, response.DictionaryVersion)
                .SetProperty(f => f.ContractVersion, response.ContractVersion)
                .SetProperty(f => f.ExtractionModelVersion, response.ModelVersion)
                .SetProperty(f => f.ExtractionPromptVersion, response.PromptVersion)
                .SetProperty(f => f.WarningsJson, warningsJson)
                .SetProperty(f => f.AiExtractionResponseJson, rawJson), ct);
        if (updated == 0)
        {
            await transaction.RollbackAsync(ct);
            return;
        }

        // All observations, grounded and not grounded (the API only shows grounded ones).
        foreach (var observation in response.Observations ?? [])
        {
            db.LabObservations.Add(new LabObservation
            {
                ExamFileId = examFileId,
                PatientId = submission.PatientId,
                TestId = observation.TestId,
                NameOriginal = observation.NameOriginal!,
                ValueNumeric = observation.ValueNumeric,
                ValueText = observation.ValueText,
                UnitOriginal = observation.UnitOriginal,
                ValueStd = observation.ValueStd,
                UnitStd = observation.UnitStd,
                RefRangeText = observation.RefRangeText,
                RefLow = observation.RefLow,
                RefHigh = observation.RefHigh,
                Flag = ParseFlag(observation.Flag!),
                // A calendar date copied from the file's procedure date, not a moment in time
                EffectiveDate = file.ProcedureDate.Date,
                Grounded = observation.Grounded!.Value
            });
        }

        if (response.Radiology is { } radiology)
        {
            db.RadiologyResults.Add(new RadiologyResult
            {
                ExamFileId = examFileId,
                Modality = radiology.Modality,
                BodyPart = radiology.BodyPart,
                // Literal report text: stored only, never returned by a patient API
                Findings = radiology.Findings,
                Impression = radiology.Impression
            });
        }

        audit.Add(
            AuditAction.ExamProcessingCompleted,
            examFileId,
            submission.PatientId,
            submission.WorkplaceId,
            details: new
            {
                observationCount = response.Observations?.Count ?? 0,
                hasRadiology = response.Radiology is not null
            });

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }

    private async Task PersistLowConfidenceAsync(
        SejilyDbContext db, IExamAuditWriter audit, TimeProvider clock,
        int examFileId, ExamFile file, AiPollResponse response,
        string rawJson, CancellationToken ct)
    {
        var submission = file.Submission;
        var now = clock.GetUtcNow().UtcDateTime;
        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        // Values hoisted out of the expression tree (same rules as PersistSuccessAsync).
        var explainable = response.Explainable ?? false;
        var extractionMethod = response.Document?.ExtractionMethod;
        var documentLanguage = response.Document?.Language;
        var pageCount = response.Document?.Pages;
        var qualityScore = response.Document?.QualityScore;
        var reportDate = ParseReportDate(response.Report?.ReportDate);
        var warningsJson = response.Warnings is { Count: > 0 }
            ? JsonSerializer.Serialize(response.Warnings)
            : null;

        var updated = await db.ExamFiles
            .Where(f => f.Id == examFileId && f.ProcessingStatus == ExamProcessingStatus.Processing)
            .ExecuteUpdateAsync(u => u
                .SetProperty(f => f.ProcessingStatus, ExamProcessingStatus.LowConfidence)
                .SetProperty(f => f.ProcessedAt, now)
                // Stored when present, otherwise false (Spec 7 step 5)
                .SetProperty(f => f.Explainable, explainable)
                .SetProperty(f => f.ExtractionMethod, extractionMethod)
                .SetProperty(f => f.DocumentLanguage, documentLanguage)
                .SetProperty(f => f.PageCount, pageCount)
                .SetProperty(f => f.QualityScore, qualityScore)
                .SetProperty(f => f.ReportDate, reportDate)
                .SetProperty(f => f.DictionaryVersion, response.DictionaryVersion)
                .SetProperty(f => f.ContractVersion, response.ContractVersion)
                .SetProperty(f => f.ExtractionModelVersion, response.ModelVersion)
                .SetProperty(f => f.ExtractionPromptVersion, response.PromptVersion)
                .SetProperty(f => f.WarningsJson, warningsJson)
                .SetProperty(f => f.AiExtractionResponseJson, rawJson), ct);
        if (updated == 0)
        {
            await transaction.RollbackAsync(ct);
            return;
        }

        audit.Add(
            AuditAction.ExamProcessingLowConfidence,
            examFileId,
            submission.PatientId,
            submission.WorkplaceId);

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }

    // 429 and 503 mean the service is busy or down, not that the file is bad.
    private static bool IsBusyStatus(int? statusCode) => statusCode is 429 or 503;

    // The wait before the next attempt: the Retry-After value when the service sent one
    // (capped), otherwise the configured backoff for the retry number (1 = first retry).
    private TimeSpan RetryDelay(int retryNumber, TimeSpan? retryAfter)
    {
        var options = _options.Value;
        if (retryAfter is { } wait && wait > TimeSpan.Zero)
        {
            return TimeSpan.FromSeconds(Math.Min(wait.TotalSeconds, Math.Max(1, options.MaxRetryAfterSeconds)));
        }

        var steps = options.RetryBackoffSeconds;
        if (steps is null || steps.Length == 0)
        {
            return TimeSpan.Zero;
        }

        return TimeSpan.FromSeconds(Math.Max(0, steps[Math.Min(retryNumber, steps.Length) - 1]));
    }

    // ---- step 6: the retry rule of OD-1 ----

    /// <summary>Returns true when the file reached its terminal Failed state.</summary>
    private async Task<bool> HandleFailedAttemptAsync(
        SejilyDbContext db, IExamAuditWriter audit, int examFileId,
        int subjectPatientId, int attemptCount, string code, bool retryable,
        Guid requestId, string? rawJson, CancellationToken ct,
        bool transient = false, TimeSpan? retryAfter = null)
    {
        // Persist the raw JSON of the last response we have, even for failed attempts.
        if (rawJson is not null)
        {
            await db.ExamFiles
                .Where(f => f.Id == examFileId)
                .ExecuteUpdateAsync(u => u
                    .SetProperty(f => f.AiExtractionResponseJson, rawJson), ct);
        }

        var current = await db.ExamFiles
            .AsNoTracking()
            .Where(f => f.Id == examFileId)
            .Select(f => new { WorkplaceId = (int?)f.Submission.WorkplaceId, f.TransientRetryCount })
            .SingleOrDefaultAsync(ct);
        var workplaceId = current?.WorkplaceId;
        var transientCount = current?.TransientRetryCount ?? 0;

        var maxRetries = _options.Value.MaxRetries;
        var canRetry = retryable
            && (transient
                ? transientCount < _options.Value.MaxTransientRetries
                : attemptCount < 1 + maxRetries);
        if (canRetry)
        {
            var newRequestId = Guid.NewGuid();
            // A transient problem only uses its own counter; the normal attempt count stays.
            var retried = transient
                ? await db.ExamFiles
                    .Where(f => f.Id == examFileId && f.ProcessingStatus == ExamProcessingStatus.Processing)
                    .ExecuteUpdateAsync(u => u
                        .SetProperty(f => f.TransientRetryCount, transientCount + 1)
                        .SetProperty(f => f.AiRequestId, newRequestId)
                        .SetProperty(f => f.AiJobId, (string?)null), ct)
                : await db.ExamFiles
                    .Where(f => f.Id == examFileId && f.ProcessingStatus == ExamProcessingStatus.Processing)
                    .ExecuteUpdateAsync(u => u
                        .SetProperty(f => f.ProcessingAttemptCount, attemptCount + 1)
                        .SetProperty(f => f.AiRequestId, newRequestId)
                        .SetProperty(f => f.AiJobId, (string?)null), ct);
            if (retried == 0)
            {
                return true; // someone else finalized it; stop
            }

            audit.Add(
                AuditAction.ExamProcessingAttemptFailed,
                examFileId,
                subjectPatientId,
                workplaceId,
                details: new { attempt = attemptCount, code, requestId = requestId.ToString("D"), transient });
            await db.SaveChangesAsync(ct);

            // Wait before the next attempt so a busy or restarting AI service can recover.
            await Task.Delay(RetryDelay(transient ? transientCount + 1 : attemptCount, retryAfter), ct);
            return false;
        }

        // Hoisted: DateTime.SpecifyKind is not translatable inside an expression tree.
        var failedAt = _clock.GetUtcNow().UtcDateTime;
        var failed = await db.ExamFiles
            .Where(f => f.Id == examFileId && f.ProcessingStatus == ExamProcessingStatus.Processing)
            .ExecuteUpdateAsync(u => u
                .SetProperty(f => f.ProcessingStatus, ExamProcessingStatus.Failed)
                .SetProperty(f => f.ProcessedAt, failedAt), ct);
        if (failed == 0)
        {
            return true;
        }

        audit.Add(
            AuditAction.ExamProcessingFailed,
            examFileId,
            subjectPatientId,
            workplaceId,
            details: new { attempt = attemptCount, code, requestId = requestId.ToString("D") });
        await db.SaveChangesAsync(ct);
        return true;
    }

    // ---- body validation of Spec 7 step 4 ----

    private bool TryValidate(AiPollResponse response, ExamReportType reportType, out string? reason)
    {
        reason = null;

        if (response.Explainable is null)
        {
            reason = "explainable_missing";
            return false;
        }

        var isLab = reportType == ExamReportType.Laboratory;

        // Observations and radiology must be consistent with the submission's report type.
        if (isLab && response.Radiology is not null)
        {
            reason = "radiology_for_lab";
            return false;
        }

        if (!isLab && response.Radiology is null)
        {
            reason = "radiology_missing";
            return false;
        }

        foreach (var observation in response.Observations ?? [])
        {
            if (string.IsNullOrEmpty(observation.NameOriginal)
                || observation.NameOriginal.Length > 200)
            {
                reason = "observation_name";
                return false;
            }

            if (observation.Grounded is null)
            {
                reason = "observation_grounded";
                return false;
            }

            if (observation.Flag is null || !TryParseFlag(observation.Flag, out _))
            {
                reason = "observation_flag";
                return false;
            }

            if (observation.TestId is { Length: > 100 }
                || observation.ValueText is { Length: > 500 }
                || observation.UnitOriginal is { Length: > 100 }
                || observation.UnitStd is { Length: > 100 }
                || observation.RefRangeText is { Length: > 255 })
            {
                // A text longer than its column is an invalid AI response,
                // never silently truncated (OD-7b).
                reason = "observation_text_too_long";
                return false;
            }
        }

        if (response.Radiology is { } radiology
            && (radiology.Modality is { Length: > 50 } || radiology.BodyPart is { Length: > 200 }))
        {
            reason = "radiology_text_too_long";
            return false;
        }

        // QualityScore has precision (5,4): anything above 9.9999 would overflow.
        if (response.Document?.QualityScore is { } score && (score < 0 || score > 9.9999m))
        {
            reason = "quality_score";
            return false;
        }

        return true;
    }

    private static bool TryParseFlag(string flag, out ObservationFlag parsed) =>
        Enum.TryParse(flag.Trim(), ignoreCase: true, out parsed)
        && Enum.IsDefined(parsed);

    private static ObservationFlag ParseFlag(string flag) =>
        Enum.TryParse<ObservationFlag>(flag.Trim(), ignoreCase: true, out var parsed)
        && Enum.IsDefined(parsed)
            ? parsed
            : ObservationFlag.Undetermined;

    private static DateTime? ParseReportDate(string? reportDate)
    {
        if (string.IsNullOrWhiteSpace(reportDate))
        {
            return null;
        }

        return DateTime.TryParse(reportDate, System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.AdjustToUniversal
            | System.Globalization.DateTimeStyles.AssumeUniversal,
            out var parsed)
            ? parsed.Date
            : null;
    }
}
