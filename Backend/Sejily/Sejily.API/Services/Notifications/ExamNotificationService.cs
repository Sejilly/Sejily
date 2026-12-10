using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;
using Sejily.API.Application.AccessRequests;
using Sejily.API.Data;
using Sejily.API.Models.Enums.Notifications;

namespace Sejily.API.Services.Notifications;

public class ExamNotificationService : IExamNotificationService
{
    private readonly SejilyDbContext _db;
    private readonly INotificationService _notifications;
    private readonly IGuardianshipService _guardianship;

    public ExamNotificationService(
        SejilyDbContext db,
        INotificationService notifications,
        IGuardianshipService guardianship)
    {
        _db = db;
        _notifications = notifications;
        _guardianship = guardianship;
    }

    public async Task NotifyFilesReceivedAsync(int submissionId, Guid? sourceOutboxId = null, CancellationToken cancellationToken = default)
    {
        var submission = await _db.ExamSubmissions
            .Where(s => s.Id == submissionId)
            .Select(s => new { s.Id, s.PatientId })
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new InvalidOperationException($"Exam submission {submissionId} does not exist.");

        // Same rule as the access requests: the verified guardians are notified instead of
        // the dependent; a patient without a guardian is notified directly.
        var recipients = await _guardianship.GetNotificationRecipientsAsync(submission.PatientId, cancellationToken);
        foreach (var recipient in recipients)
        {
            int? subjectPatientId = recipient == submission.PatientId ? null : submission.PatientId;

            await _notifications.NotifyAsync(
                NotificationType.ExamFilesReceived,
                recipient,
                subjectPatientId,
                requestId: null,
                sourceOutboxId: sourceOutboxId is null ? null : RecipientSourceId(sourceOutboxId.Value, recipient),
                submissionId: submissionId,
                cancellationToken: cancellationToken);
        }
    }

    public Task NotifyFileRejectedAsync(int examFileId, CancellationToken cancellationToken = default) =>
        NotifyCenterDoctorAsync(
            NotificationType.ExamFileRejected, examFileId, cancellationToken);

    public Task NotifyVerificationExpiredAsync(int examFileId, CancellationToken cancellationToken = default) =>
        NotifyCenterDoctorAsync(
            NotificationType.ExamVerificationExpired, examFileId, cancellationToken);

    // Both doctor notifications have the same shape: the recipient is the doctor who sent
    // the file, and the row points at the submission and the file.
    private async Task NotifyCenterDoctorAsync(
        NotificationType type, int examFileId, CancellationToken cancellationToken)
    {
        var file = await _db.ExamFiles
            .Where(f => f.Id == examFileId)
            .Select(f => new { f.Id, f.SubmissionId, DoctorId = f.Submission.DoctorId })
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new InvalidOperationException($"Exam file {examFileId} does not exist.");

        await _notifications.NotifyAsync(
            type,
            file.DoctorId,
            subjectPatientId: null,
            requestId: null,
            submissionId: file.SubmissionId,
            examFileId: examFileId,
            cancellationToken: cancellationToken);
    }

    private static Guid RecipientSourceId(Guid sourceId, int recipientUserId)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes($"{sourceId:N}:{recipientUserId}"));
        return new Guid(hash[..16]);
    }
}
