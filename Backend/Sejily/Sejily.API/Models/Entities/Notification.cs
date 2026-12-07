using Sejily.API.Models.Enums.Notifications;

namespace Sejily.API.Models.Entities;

public class Notification
{
    public int NotificationId { get; set; }

    // Doctor, patient or guardian (logged-in user id)
    public int RecipientUserId { get; set; }

    // Dependent patient when the recipient is a guardian
    public int? SubjectPatientId { get; set; }

    public NotificationType Type { get; set; }

    // Opens the request page when tapped. Null for types not tied to a request.
    public int? RequestId { get; set; }

    // Makes outbox delivery idempotent, including repeatable notification types such as extensions.
    public Guid? SourceOutboxId { get; set; }

    public DateTime CreatedAt { get; set; }

    public bool IsRead { get; set; }

    // Soft delete; does not affect the request
    public DateTime? DeletedAt { get; set; }

    // F7 notifications: the exam submission / file they refer to. Null for F6 notifications.
    public int? SubmissionId { get; set; }

    public int? ExamFileId { get; set; }

    public User RecipientUser { get; set; } = null!;
    public Patient? SubjectPatient { get; set; }
    public AccessRequest? Request { get; set; }
    public ExamSubmission? Submission { get; set; }
    public ExamFile? ExamFile { get; set; }
}
