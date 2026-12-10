using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Sejily.API.Data;
using Sejily.API.Models.Enums.AuditLog;
using Sejily.API.Models.Enums.F7Request;
using Sejily.API.Services.Audit;
using Sejily.API.Services.Exams.Ai;
using Sejily.API.DTOs.Exams;
using Sejily.API.Settings;

namespace Sejily.API.Services.Exams;

// The "explain this result" workflow of the patient's exam page. One AI call per file:
// a database claim (ExplanationInProgress) makes concurrent calls return 409, a stored
// terminal result is returned without another call, and a technical failure stores
// nothing so the button stays Enabled and the user can retry.
public class ExamExplanationService : IExamExplanationService
{
    private readonly SejilyDbContext _db;
    private readonly IAiExtractionClient _client;
    private readonly IExamAuditWriter _audit;
    private readonly TimeProvider _clock;
    private readonly IOptions<ExamProcessingOptions> _options;
    private readonly ILogger<ExamExplanationService>? _logger;

    public ExamExplanationService(
        SejilyDbContext db,
        IAiExtractionClient client,
        IExamAuditWriter audit,
        TimeProvider clock,
        IOptions<ExamProcessingOptions> options,
        ILogger<ExamExplanationService>? logger = null)
    {
        _db = db;
        _client = client;
        _audit = audit;
        _clock = clock;
        _options = options;
        _logger = logger;
    }

    public async Task<ExplainResult> ExplainAsync(
        int examFileId, int activeUserId, CancellationToken cancellationToken)
    {
        var file = await _db.ExamFiles
            .Include(f => f.Submission)
            .Include(f => f.Explanation)
            .SingleOrDefaultAsync(f => f.Id == examFileId
                                       && f.Submission.PatientId == activeUserId
                                       && f.VerificationStatus == ExamVerificationStatus.Verified,
                cancellationToken);
        if (file is null)
        {
            return new ExplainResult { Outcome = ExplainOutcome.NotFound, Response = null };
        }

        var button = ExamExplainViews.Button(file);

        // A stored terminal result is returned without another AI call.
        if (file.Explanation is { Status: ExamExplanationStatus.Generated or ExamExplanationStatus.InsufficientData })
        {
            return Completed(file);
        }

        if (button.State != ExplainButtonState.Enabled)
        {
            return new ExplainResult
            {
                Outcome = ExplainOutcome.NotAvailable,
                Response = null,
                NotAvailableReasonCode = button.ReasonCode,
                NotAvailableMessage = button.Message
            };
        }

        // Database-atomic claim; the in-memory state is never the only protection.
        var now = _clock.GetUtcNow().UtcDateTime;
        // A crash between the claim and the release must not lock the file forever: a
        // claim older than this is taken over by the next request.
        var staleBefore = now - TimeSpan.FromSeconds(Math.Max(1, _options.Value.ExplainClaimStaleSeconds));
        var claimed = await _db.ExamFiles
            .Where(f => f.Id == examFileId
                        && f.ProcessingStatus == ExamProcessingStatus.Success
                        && f.Explainable == true
                        && (!f.ExplanationInProgress || f.ExplanationStartedAt < staleBefore))
            .ExecuteUpdateAsync(u => u
                .SetProperty(f => f.ExplanationInProgress, true)
                .SetProperty(f => f.ExplanationStartedAt, now), cancellationToken);
        if (claimed == 0)
        {
            // Re-read: a held (fresh) claim means a concurrent call; a stored result means
            // that call just finished; anything else is a state that changed since the load.
            var latest = await _db.ExamFiles
                .AsNoTracking()
                .Include(f => f.Explanation)
                .SingleAsync(f => f.Id == examFileId, cancellationToken);
            if (latest.Explanation is not null)
            {
                return Completed(latest, latest.Explanation);
            }

            var latestButton = ExamExplainViews.Button(latest);
            var held = latest.ExplanationInProgress && latest.ExplanationStartedAt >= staleBefore;
            return new ExplainResult
            {
                Outcome = held ? ExplainOutcome.InProgress : ExplainOutcome.NotAvailable,
                Response = null,
                NotAvailableReasonCode = latestButton.ReasonCode,
                NotAvailableMessage = latestButton.Message
            };
        }

        try
        {
            return await ExplainClaimedAsync(file, now, cancellationToken);
        }
        catch
        {
            // The claim must not outlive this request, whatever went wrong (also when the
            // app dropped the connection, so the release ignores the request token).
            await ReleaseClaimAsync(examFileId, CancellationToken.None);
            throw;
        }
    }

    private async Task<ExplainResult> ExplainClaimedAsync(
        Models.Entities.ExamFile file, DateTime now, CancellationToken cancellationToken)
    {
        var examFileId = file.Id;
        var requestId = Guid.NewGuid();
        var request = await BuildRequestAsync(file, requestId, cancellationToken);

        // The explain call may take at most ExplainTimeoutSeconds; a timeout is a technical failure.
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(Math.Max(1, _options.Value.ExplainTimeoutSeconds)));

        string rawJson;
        AiExplainResponse response;
        try
        {
            (response, rawJson) = await _client.ExplainAsync(request, timeout.Token);
        }
        catch (Exception ex) when (ex is AiClientException or HttpRequestException
                                   || (ex is OperationCanceledException && !cancellationToken.IsCancellationRequested))
        {
            var code = ex is AiClientException ai
                ? ai.Code
                : (ex is OperationCanceledException) ? "TIMEOUT" : "NETWORK_ERROR";
            return await TechnicalFailureAsync(file, examFileId, code, cancellationToken);
        }

        var status = response.Status?.ToLowerInvariant();
        if (status == "insufficient_data")
        {
            await PersistInsufficientDataAsync(file, examFileId, requestId, response, rawJson, now, cancellationToken);
            return Completed(file);
        }

        string? invalidReason = null;
        if (status == "ok" && TryMapItems(response, request, out var items, out invalidReason))
        {
            await PersistGeneratedAsync(file, examFileId, requestId, response, items!, rawJson, now, cancellationToken);
            return Completed(file);
        }

        // An unclear reply is a technical failure: 503, nothing stored (retryable).
        return await TechnicalFailureAsync(file, examFileId, "INVALID_RESPONSE", cancellationToken,
            detail: invalidReason);
    }

    // The button/explanation body of the stored or freshly persisted state.
    private ExplainResult Completed(Models.Entities.ExamFile file) =>
        Completed(file, _db.Entry(file).Reference(f => f.Explanation).CurrentValue);

    private static ExplainResult Completed(
        Models.Entities.ExamFile file, Models.Entities.ExamExplanation? explanation)
    {
        return new ExplainResult
        {
            Outcome = ExplainOutcome.Completed,
            Response = new DTOs.Exams.ExplainResponse
            {
                ExamFileId = file.Id,
                Explanation = ExamExplainViews.Explanation(explanation),
                ExplainButton = ExamExplainViews.Button(file)
            }
        };
    }

    private async Task<AiExplainRequest> BuildRequestAsync(
        Models.Entities.ExamFile file, Guid requestId, CancellationToken cancellationToken)
    {
        var request = new AiExplainRequest
        {
            RequestId = requestId,
            Language = _options.Value.ExplanationLanguage,
            ReportType = file.Submission.ReportType == ExamReportType.Radiology
                ? "radiology"
                : "laboratory"
        };

        if (file.Submission.ReportType == ExamReportType.Radiology)
        {
            var radiology = await _db.RadiologyResults
                .AsNoTracking()
                .SingleOrDefaultAsync(r => r.ExamFileId == file.Id, cancellationToken);
            request.Radiology = radiology is null
                ? new AiExplainRadiology()
                : new AiExplainRadiology
                {
                    BodyPart = radiology.BodyPart,
                    Findings = radiology.Findings,
                    Impression = radiology.Impression
                };
            return request;
        }

        // Grounded rows only, in id order; the integer id is the stable observation
        // identity, sent as its plain text form (e.g. "501").
        // The AI service accepts a limited number of observations; one extra row tells
        // us that the report has more than the limit.
        var maxObservations = Math.Max(1, _options.Value.ExplainMaxObservations);
        var rows = await _db.LabObservations
            .AsNoTracking()
            .Where(o => o.ExamFileId == file.Id && o.Grounded)
            .OrderBy(o => o.Id)
            .Take(maxObservations + 1)
            .ToListAsync(cancellationToken);
        if (rows.Count > maxObservations)
        {
            rows.RemoveAt(rows.Count - 1);
            _logger?.LogWarning(
                "Exam file {ExamFileId}: more than {Max} observations, only the first {Max} are sent.",
                file.Id, maxObservations, maxObservations);
        }

        request.Observations = rows
            .Select(o => new AiExplainObservation
            {
                TestId = o.TestId,
                ObservationId = o.Id.ToString(
                    System.Globalization.CultureInfo.InvariantCulture),
                Name = o.NameOriginal,
                Value = o.ValueNumeric ?? (object?)o.ValueText,
                Unit = o.UnitOriginal,
                RefRangeText = o.RefRangeText,
                // The contract spells flags in lowercase: low | normal | high | undetermined.
                Flag = o.Flag.ToString().ToLowerInvariant()
            })
            .ToList();
        return request;
    }

    // Every returned item must be one that was sent, once, with non-empty text. The AI
    // may explain fewer observations than were sent; a lab reply with no item at all, an
    // unknown id or a malformed item is not stored.
    private static bool TryMapItems(
        AiExplainResponse response, AiExplainRequest request,
        out List<ExplanationItemView>? items, out string? reason)
    {
        items = null;
        reason = null;

        if (response.Explanations is null || response.OverallSummary is null || response.Disclaimer is null)
        {
            reason = "missing_fields";
            return false;
        }

        var mapped = new List<ExplanationItemView>(response.Explanations.Count);
        var seen = new HashSet<int>();
        foreach (var item in response.Explanations)
        {
            if (item.ObservationId is null
                || !int.TryParse(item.ObservationId,
                    System.Globalization.NumberStyles.Integer,
                    System.Globalization.CultureInfo.InvariantCulture, out var id)
                || string.IsNullOrEmpty(item.Text))
            {
                reason = "malformed_item";
                return false;
            }

            if (!seen.Add(id))
            {
                reason = "duplicate_item";
                return false;
            }

            mapped.Add(new ExplanationItemView { ObservationId = id, Text = item.Text });
        }

        var expected = request.Observations
    .Select(o => int.Parse(o.ObservationId,
        System.Globalization.CultureInfo.InvariantCulture))
    .ToHashSet();
        if (mapped.Any(m => !expected.Contains(m.ObservationId)))
        {
            reason = "unknown_observation_id";
            return false;
        }

        if (expected.Count > 0 && mapped.Count == 0)
        {
            reason = "no_explanations";
            return false;
        }

        items = mapped.OrderBy(m => m.ObservationId).ToList();
        return true;
    }

    private async Task PersistGeneratedAsync(
        Models.Entities.ExamFile file, int examFileId, Guid requestId,
        AiExplainResponse response, List<ExplanationItemView> items,
        string rawJson, DateTime now, CancellationToken cancellationToken)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);

        _db.ExamExplanations.Add(new Models.Entities.ExamExplanation
        {
            ExamFileId = examFileId,
            AiRequestId = requestId,
            Language = _options.Value.ExplanationLanguage,
            Status = ExamExplanationStatus.Generated,
            ExplanationsJson = JsonSerializer.Serialize(items,
                new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase }),
            OverallSummary = response.OverallSummary,
            Disclaimer = response.Disclaimer,
            ContractVersion = response.ContractVersion ?? "unknown",
            ModelVersion = response.ModelVersion,
            PromptVersion = response.PromptVersion,
            // Raw AI reply: stored only, never returned by an API or logged.
            AiResponseJson = rawJson,
            RespondedAt = now,
            GeneratedAt = now
        });
        await ReleaseClaimAsync(examFileId, cancellationToken);

        _audit.Add(
            AuditAction.ExamExplanationGenerated,
            examFileId,
            file.Submission.PatientId,
            file.Submission.WorkplaceId);

        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private async Task PersistInsufficientDataAsync(
        Models.Entities.ExamFile file, int examFileId, Guid requestId,
        AiExplainResponse response, string rawJson, DateTime now, CancellationToken cancellationToken)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);

        // Terminal: the button stays closed from now on, and the AI is never called
        // again for this file.
        _db.ExamExplanations.Add(new Models.Entities.ExamExplanation
        {
            ExamFileId = examFileId,
            AiRequestId = requestId,
            Language = _options.Value.ExplanationLanguage,
            Status = ExamExplanationStatus.InsufficientData,
            ExplanationsJson = null,
            OverallSummary = null,
            Disclaimer = null,
            ContractVersion = response.ContractVersion ?? "unknown",
            ModelVersion = response.ModelVersion,
            PromptVersion = response.PromptVersion,
            AiResponseJson = rawJson,
            RespondedAt = now,
            GeneratedAt = null
        });
        await ReleaseClaimAsync(examFileId, cancellationToken);

        _audit.Add(
            AuditAction.ExamExplanationInsufficientData,
            examFileId,
            file.Submission.PatientId,
            file.Submission.WorkplaceId);

        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    // A technical failure persists nothing terminal: the claim is released, the
    // failure is audited, and the button stays Enabled.
    private async Task<ExplainResult> TechnicalFailureAsync(
        Models.Entities.ExamFile file, int examFileId, string code,
        CancellationToken cancellationToken, string? detail = null)
    {
        await ReleaseClaimAsync(examFileId, CancellationToken.None);

        _audit.Add(
            AuditAction.ExamExplanationFailed,
            examFileId,
            file.Submission.PatientId,
            file.Submission.WorkplaceId,
            details: new { code, detail });
        await _db.SaveChangesAsync(cancellationToken);

        return new ExplainResult { Outcome = ExplainOutcome.TechnicalFailure, Response = null };
    }

    // The release always targets this one file; a crashed request leaves a stale
    // claim that the staleness window of the claim takes over.
    private async Task ReleaseClaimAsync(int examFileId, CancellationToken cancellationToken)
    {
        await _db.ExamFiles
            .Where(f => f.Id == examFileId && f.ExplanationInProgress)
            .ExecuteUpdateAsync(u => u
                .SetProperty(f => f.ExplanationInProgress, false)
                .SetProperty(f => f.ExplanationStartedAt, (DateTime?)null), cancellationToken);
    }
}
