namespace Sejily.API.Application.ExamVerification;

/// <summary>
/// Called by F7.3 after it changes the tracked submission to Submitted but before saving it.
/// It adds durable notification intents to that same save operation.
/// </summary>
public interface IExamSubmissionConfirmationHandler
{
    Task HandleAsync(int submissionId, CancellationToken cancellationToken = default);
}
