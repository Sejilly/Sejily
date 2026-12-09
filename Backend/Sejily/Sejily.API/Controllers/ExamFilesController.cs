using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sejily.API.Application.ExamVerification;
using Sejily.API.Application.AccessRequests;
using Sejily.API.Data;
using Sejily.API.DTOs.ExamVerification;
using Sejily.API.Extensions;
using Sejily.API.Models.Enums.AuditLog;
using Sejily.API.Models.Enums.F7Request;
using Sejily.API.Services.Audit;
using Sejily.API.Services.Interfaces;

namespace Sejily.API.Controllers;

[ApiController]
[Route("api/exam-files/patient")]
[Authorize(Policy = "PatientOnly")]
public sealed class ExamFilesController(
    IExamVerificationQueries queries,
    ExamVerificationService verification,
    SejilyDbContext db,
    IExamFileStorageService storage,
    IExamAuditWriter audit,
    IClock clock) : ControllerBase
{
    [HttpGet("incoming")]
    public async Task<ActionResult<IncomingExamListResponse>> Incoming([FromQuery] string? search, [FromQuery] string? type, CancellationToken ct)
    {
        if (!TryType(type, out var reportType)) return BadFilter();
        var patientId = ActivePatientId();
        return Ok(await queries.GetIncomingAsync(patientId, search, reportType, ct));
    }

    [HttpGet("records")]
    public async Task<ActionResult<IReadOnlyList<ExamRecordResponse>>> Records([FromQuery] string? search, [FromQuery] string? type, CancellationToken ct)
    {
        if (!TryType(type, out var reportType)) return BadFilter();
        return Ok(await queries.GetRecordsAsync(ActivePatientId(), search, reportType, ct));
    }

    [HttpGet("submissions/{submissionId:int}")]
    public async Task<ActionResult<ExamVerificationSubmissionResponse>> Submission(int submissionId, CancellationToken ct)
    {
        var item = await queries.GetSubmissionAsync(submissionId, ActivePatientId(), ct);
        return item is null ? NotFound() : Ok(item);
    }

    [HttpPost("files/{fileId:int}/accept")]
    public async Task<ActionResult<ExamFileVerificationActionResponse>> Accept(int fileId, CancellationToken ct)
    {
        var actor = await GetActorAsync(ct);
        if (actor is null) return Forbid();
        return await ExecuteAsync(() => verification.AcceptAsync(new AcceptExamFile(fileId, actor), ct), fileId, "Exam file verified.");
    }

    [HttpPost("files/{fileId:int}/reject")]
    public async Task<ActionResult<ExamFileVerificationActionResponse>> Reject(int fileId, [FromBody] RejectExamFileRequest? request, CancellationToken ct)
    {
        if (request?.Confirmed != true)
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Confirmation required", detail: "Set confirmed to true after the patient confirms this action.");
        var actor = await GetActorAsync(ct);
        if (actor is null) return Forbid();
        return await ExecuteAsync(() => verification.RejectAsync(new RejectExamFile(fileId, true, actor), ct), fileId, "Exam file not accepted.");
    }

    [HttpGet("files/{fileId:int}")]
    public async Task<ActionResult<ExamFileDetailsResponse>> Details(int fileId, CancellationToken ct)
    {
        var item = await queries.GetVerifiedFileAsync(fileId, ActivePatientId(), ct);
        return item is null ? NotFound() : Ok(item);
    }

    [HttpGet("files/{fileId:int}/pdf")]
    public async Task<ActionResult<FileContentResult>> Pdf(int fileId, CancellationToken ct)
    {
        var patientId = ActivePatientId();
        var file = await db.ExamFiles
            .Include(f => f.Submission)
                .ThenInclude(s => s.Workplace)
            .SingleOrDefaultAsync(f => f.Id == fileId && f.Submission.PatientId == patientId, ct);
        if (file is null || file.GetEffectiveVerificationStatus(clock.UtcNow) != ExamVerificationStatus.Verified)
            return NotFound();
        try
        {
            var bytes = await storage.ReadFileAsync(file.FileRef, ct);
            audit.Add(AuditAction.ExamFilePdfDownloaded, file.Id, patientId, file.Submission.WorkplaceId,
                User.GetLoggedInUserId(), new { actorIsGuardian = User.IsActingAsDependent() });
            await db.SaveChangesAsync(ct);
            var downloadName = ExamFileNameBuilder.Build(
                file.ExamName,
                file.ProcedureDate,
                file.Submission.Workplace.Name);
            return File(bytes, "application/pdf", downloadName);
        }
        catch (IOException) { return NotFound(); }
        catch (UnauthorizedAccessException) { return NotFound(); }
    }

    private int ActivePatientId() => User.GetActiveUserId()
        ?? throw new InvalidOperationException("The active account id is missing from the token.");

    private async Task<ExamVerificationActingContext?> GetActorAsync(CancellationToken ct)
    {
        var active = User.GetActiveUserId();
        var loggedIn = User.GetLoggedInUserId();
        if (active is null || loggedIn is null) return null;
        if (active == loggedIn) return new ExamVerificationActingContext(active.Value, active.Value, false);
        // The service independently checks the guardianship relation before changing state.
        return new ExamVerificationActingContext(loggedIn.Value, active.Value, true);
    }

    private async Task<ActionResult<ExamFileVerificationActionResponse>> ExecuteAsync(Func<Task> action, int fileId, string message)
    {
        try { await action(); return Ok(new ExamFileVerificationActionResponse(fileId, message)); }
        catch (ExamVerificationUseCaseException ex) { return UseCaseProblem(ex); }
    }

    private ActionResult UseCaseProblem(ExamVerificationUseCaseException ex) => ex.Error switch
    {
        ExamVerificationUseCaseError.NotFound => NotFound(new { message = ex.Message }),
        ExamVerificationUseCaseError.Forbidden => base.Problem(statusCode: StatusCodes.Status403Forbidden, title: "Access denied", detail: ex.Message),
        ExamVerificationUseCaseError.Expired => base.Problem(statusCode: StatusCodes.Status410Gone, title: "Verification expired", detail: ex.Message),
        ExamVerificationUseCaseError.Validation => base.Problem(statusCode: StatusCodes.Status400BadRequest, title: "Invalid verification action", detail: ex.Message),
        ExamVerificationUseCaseError.Conflict => base.Problem(statusCode: StatusCodes.Status409Conflict, title: "Exam file changed", detail: ex.Message),
        _ => base.Problem(statusCode: StatusCodes.Status409Conflict, title: "Exam file cannot be changed", detail: ex.Message)
    };

    private static bool TryType(string? input, out ExamReportType? type)
    {
        type = null;
        if (string.IsNullOrWhiteSpace(input) || input.Equals("both", StringComparison.OrdinalIgnoreCase)) return true;
        if (Enum.TryParse<ExamReportType>(input, true, out var parsed)) { type = parsed; return true; }
        return false;
    }

    private ActionResult BadFilter() => base.Problem(statusCode: StatusCodes.Status400BadRequest,
        title: "Invalid exam type", detail: "type must be Laboratory, Radiology, or both.");
}
