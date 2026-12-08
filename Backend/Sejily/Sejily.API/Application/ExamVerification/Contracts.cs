using Sejily.API.Models.Entities;
using Sejily.API.Models.Enums.F7Request;

namespace Sejily.API.Application.ExamVerification;

public sealed record ExamVerificationActingContext(int UserId, int ActivePatientId, bool IsGuardian);
public sealed record AcceptExamFile(int FileId, ExamVerificationActingContext Actor);
public sealed record RejectExamFile(int FileId, bool Confirmed, ExamVerificationActingContext Actor);

public enum ExamVerificationUseCaseError { NotFound, Forbidden, InvalidState, Expired, Validation, Conflict }

public sealed class ExamVerificationUseCaseException(ExamVerificationUseCaseError error, string message, Exception? inner = null)
    : Exception(message, inner)
{
    public ExamVerificationUseCaseError Error { get; } = error;
}

/// <summary>Implemented by the OCR owner. The default intentionally does nothing because the existing OCR worker scans verified files.</summary>
public interface IExamFileProcessingTrigger
{
    Task OnFileVerifiedAsync(int examFileId, CancellationToken cancellationToken = default);
}

public sealed class NoOpExamFileProcessingTrigger : IExamFileProcessingTrigger
{
    public Task OnFileVerifiedAsync(int examFileId, CancellationToken cancellationToken = default) => Task.CompletedTask;
}

/// <summary>F7.3 calls this after its submission-confirmation transaction commits.</summary>
public interface IExamSubmissionConfirmationHandler
{
    Task HandleAsync(int submissionId, CancellationToken cancellationToken = default);
}

public sealed record ExamSubmissionConfirmed(int SubmissionId, DateTime OccurredAt);

public sealed record IncomingExamFileResponse(
    int FileId, string ExamName, DateTime ProcedureDate, string Status, bool CanAccept, bool CanReject);
public sealed record IncomingExamSubmissionResponse(
    int SubmissionId, string CenterName, string Type, DateTime SentAt, DateTime VerificationDeadlineUtc,
    bool VerificationExpired, IReadOnlyList<IncomingExamFileResponse> Files);
public sealed record IncomingExamListResponse(int PendingSubmissionCount, IReadOnlyList<IncomingExamSubmissionResponse> Items);
public sealed record ExamRecordResponse(int FileId, int SubmissionId, string CenterName, string Type, string ExamName,
    DateTime ProcedureDate, DateTime AddedToRecordAt);
public sealed record ExamVerificationSubmissionResponse(int SubmissionId, string CenterName, string Type, DateTime SentAt,
    DateTime VerificationDeadlineUtc, bool VerificationExpired, int? LinkedOrderId, IReadOnlyList<IncomingExamFileResponse> Files);
public sealed record ExamFileDetailsResponse(int FileId, int SubmissionId, string CenterName, string Type, string ExamName,
    DateTime ProcedureDate, DateTime AddedToRecordAt, string ProcessingStatus, int? LinkedOrderId);

public interface IExamVerificationQueries
{
    Task<IncomingExamListResponse> GetIncomingAsync(int patientId, string? search, ExamReportType? type, CancellationToken ct = default);
    Task<IReadOnlyList<ExamRecordResponse>> GetRecordsAsync(int patientId, string? search, ExamReportType? type, CancellationToken ct = default);
    Task<ExamVerificationSubmissionResponse?> GetSubmissionAsync(int submissionId, int patientId, CancellationToken ct = default);
    Task<ExamFileDetailsResponse?> GetVerifiedFileAsync(int fileId, int patientId, CancellationToken ct = default);
}
