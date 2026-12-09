using Sejily.API.Models.Enums.F7Request;

namespace Sejily.API.Application.ExamVerification;

/// <summary>Read boundary used by the patient exam-files controller.</summary>
public interface IExamVerificationQueries
{
    Task<IncomingExamListResponse> GetIncomingAsync(
        int patientId,
        string? search,
        ExamReportType? type,
        CancellationToken ct = default);

    Task<IReadOnlyList<ExamRecordResponse>> GetRecordsAsync(
        int patientId,
        string? search,
        ExamReportType? type,
        CancellationToken ct = default);

    Task<ExamVerificationSubmissionResponse?> GetSubmissionAsync(
        int submissionId,
        int patientId,
        CancellationToken ct = default);

    Task<ExamFileDetailsResponse?> GetVerifiedFileAsync(
        int fileId,
        int patientId,
        CancellationToken ct = default);
}
