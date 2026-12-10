using Sejily.API.Models.Enums.Notifications;

namespace Sejily.API.Services.Notifications;

/// <summary>
/// The three F7 exam notifications. The developers who change a submission or an exam file
/// call these INSIDE their own transaction, before their SaveChanges; the notification is
/// saved with their change and the push is sent after the commit.
/// Idempotency comes from the caller: the status change must be guarded by the expected
/// current status, so a second run changes nothing and notifies nobody.
/// </summary>
public interface IExamNotificationService
{
    /// <summary>One notification per submission: exam files are waiting for the patient's check.</summary>
    Task NotifyFilesReceivedAsync(int submissionId, Guid? sourceOutboxId = null, CancellationToken cancellationToken = default);

    /// <summary>One notification per file, to the center doctor who sent it.</summary>
    Task NotifyFileRejectedAsync(int examFileId, CancellationToken cancellationToken = default);

    /// <summary>One notification per file, to the center doctor who sent it.</summary>
    Task NotifyVerificationExpiredAsync(int examFileId, CancellationToken cancellationToken = default);
}
