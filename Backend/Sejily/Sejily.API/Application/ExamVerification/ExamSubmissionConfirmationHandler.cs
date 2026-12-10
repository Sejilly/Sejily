using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Sejily.API.Application.AccessRequests;
using Sejily.API.Data;
using Sejily.API.Models.Entities;
using Sejily.API.Models.Enums.F7Request;
using Sejily.API.Models.Enums.Notifications;

namespace Sejily.API.Application.ExamVerification;

/// <summary>
/// F7.3 integration point. It writes one durable intent per patient-side recipient into the
/// caller's DbContext; the caller persists it together with the Submitted/Pending transition.
/// </summary>
public sealed class ExamSubmissionConfirmationHandler(SejilyDbContext db, IGuardianshipService guardianship)
    : IExamSubmissionConfirmationHandler
{
    public async Task HandleAsync(int submissionId, CancellationToken cancellationToken = default)
    {
        // FindAsync first observes the tracked Submitted entity, which lets this method run before SaveChanges.
        var submission = db.ExamSubmissions.Local.SingleOrDefault(s => s.Id == submissionId)
            ?? await db.ExamSubmissions.SingleOrDefaultAsync(s => s.Id == submissionId, cancellationToken);
        if (submission is null || submission.Status != ExamSubmissionStatus.Submitted || submission.SubmittedAt is null)
            throw new InvalidOperationException($"Exam submission {submissionId} must be Submitted before its notification can be queued.");

        var recipients = await guardianship.GetNotificationRecipientsAsync(submission.PatientId, cancellationToken);
        foreach (var recipientUserId in recipients)
        {
            var outboxId = SourceId(submission.Id, recipientUserId);
            var exists = db.ExamNotificationOutbox.Local.Any(x => x.OutboxId == outboxId)
                || await db.ExamNotificationOutbox.AnyAsync(x => x.OutboxId == outboxId, cancellationToken);
            if (exists) continue;

            db.ExamNotificationOutbox.Add(new ExamNotificationOutbox
            {
                OutboxId = outboxId,
                Type = NotificationType.ExamFilesReceived,
                RecipientUserId = recipientUserId,
                SubjectPatientId = recipientUserId == submission.PatientId ? null : submission.PatientId,
                SubmissionId = submission.Id,
                OccurredAt = submission.SubmittedAt.Value
            });
        }
    }

    private static Guid SourceId(int submissionId, int recipientUserId)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes($"exam-submission-confirmed:{submissionId}:{recipientUserId}"));
        return new Guid(hash[..16]);
    }
}
