namespace Sejily.API.Services.Exams;

public interface IExamDetailsService
{
    /// <summary>
    /// The exam details page for one exam file. Returns null when the file does not
    /// exist, does not belong to the active patient, or is not verified (404 hides
    /// existence; rejected and expired files answer 404 too).
    /// </summary>
    Task<DTOs.Exams.ExamDetailsResponse?> GetAsync(int examFileId, int activeUserId, CancellationToken cancellationToken);
}
