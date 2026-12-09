namespace Sejily.API.Application.ExamVerification;

// Safe contracts returned to the patient frontend. No storage references are exposed.
public sealed record IncomingExamFileResponse(
    int FileId,
    string ExamName,
    DateTime ProcedureDate,
    string Status,
    bool CanAccept,
    bool CanReject);

public sealed record IncomingExamSubmissionResponse(
    int SubmissionId,
    string CenterName,
    string Type,
    DateTime SentAt,
    DateTime VerificationDeadlineUtc,
    bool VerificationExpired,
    IReadOnlyList<IncomingExamFileResponse> Files);

public sealed record IncomingExamListResponse(
    int PendingSubmissionCount,
    IReadOnlyList<IncomingExamSubmissionResponse> Items);

public sealed record ExamRecordResponse(
    int FileId,
    int SubmissionId,
    string CenterName,
    string Type,
    string ExamName,
    DateTime ProcedureDate,
    DateTime AddedToRecordAt);

/// <summary>Full page contract for reviewing one doctor submission before deciding each file.</summary>
public sealed record ExamVerificationSubmissionResponse(
    int SubmissionId,
    string DoctorName,
    string CenterName,
    string Type,
    DateTime SentAt,
    DateTime VerificationDeadlineUtc,
    bool VerificationExpired,
    int? LinkedOrderId,
    IReadOnlyList<IncomingExamFileResponse> Files);

public sealed record ExamFileDetailsResponse(
    int FileId,
    int SubmissionId,
    string CenterName,
    string Type,
    string ExamName,
    DateTime ProcedureDate,
    DateTime AddedToRecordAt,
    string ProcessingStatus,
    int? LinkedOrderId);
