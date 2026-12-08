using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Sejily.API.Data;
using Sejily.API.Models.Enums.F7Request;
using Sejily.API.Services.Notifications;

namespace Sejily.API.Application.ExamVerification;

/// <summary>
/// F7.3 integration point. Call after the confirmation transaction commits; the deterministic
/// source id makes repeat delivery safe even if the confirming request retries.
/// </summary>
public sealed class ExamSubmissionConfirmationHandler(SejilyDbContext db, IExamNotificationService notifications)
    : IExamSubmissionConfirmationHandler
{
    public async Task HandleAsync(int submissionId, CancellationToken cancellationToken = default)
    {
        var confirmed = await db.ExamSubmissions.AsNoTracking().AnyAsync(s => s.Id == submissionId &&
            s.Status == ExamSubmissionStatus.Submitted && s.SubmittedAt != null, cancellationToken);
        if (!confirmed) return;
        await notifications.NotifyFilesReceivedAsync(submissionId, SourceId(submissionId), cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
    }

    private static Guid SourceId(int submissionId)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes($"exam-submission-confirmed:{submissionId}"));
        return new Guid(hash[..16]);
    }
}
