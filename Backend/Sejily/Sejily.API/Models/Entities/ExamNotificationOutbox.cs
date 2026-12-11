using Sejily.API.Models.Enums.Notifications;

namespace Sejily.API.Models.Entities;

/// <summary>
/// A durable F7 notification intent. It is inserted in the same save as the exam state change
/// and delivered later by <c>ExamNotificationOutboxDispatcher</c>.
/// </summary>
public class ExamNotificationOutbox
{
    public Guid OutboxId { get; set; }

    public NotificationType Type { get; set; }

    public int RecipientUserId { get; set; }

    public int? SubjectPatientId { get; set; }

    public int SubmissionId { get; set; }

    public int? ExamFileId { get; set; }

    public DateTime OccurredAt { get; set; }

    public DateTime? ProcessedAt { get; set; }

    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    public User RecipientUser { get; set; } = null!;

    public Patient? SubjectPatient { get; set; }

    public ExamSubmission Submission { get; set; } = null!;

    public ExamFile? ExamFile { get; set; }
}
