using System.ComponentModel.DataAnnotations.Schema;
using Sejily.API.Models.Enums.F7Request;

namespace Sejily.API.Models.Entities;

public enum ExamVerificationActorRole { Patient, Guardian, System }

public sealed record ExamVerificationActor(int UserId, ExamVerificationActorRole Role, int PatientId);

public abstract record ExamVerificationDomainEvent(
    DateTime OccurredAt,
    int ExamFileId,
    int SubmissionId,
    int PatientId,
    int DoctorId,
    int WorkplaceId,
    ExamVerificationActor? Actor);

public sealed record ExamFileVerified(
    DateTime OccurredAt, int ExamFileId, int SubmissionId, int PatientId, int DoctorId, int WorkplaceId,
    ExamVerificationActor Actor)
    : ExamVerificationDomainEvent(OccurredAt, ExamFileId, SubmissionId, PatientId, DoctorId, WorkplaceId, Actor);

public sealed record ExamFileRejected(
    DateTime OccurredAt, int ExamFileId, int SubmissionId, int PatientId, int DoctorId, int WorkplaceId,
    ExamVerificationActor Actor)
    : ExamVerificationDomainEvent(OccurredAt, ExamFileId, SubmissionId, PatientId, DoctorId, WorkplaceId, Actor);

public sealed record ExamFileVerificationExpired(
    DateTime OccurredAt, int ExamFileId, int SubmissionId, int PatientId, int DoctorId, int WorkplaceId)
    : ExamVerificationDomainEvent(OccurredAt, ExamFileId, SubmissionId, PatientId, DoctorId, WorkplaceId, null);

public enum ExamVerificationError { Forbidden, InvalidState, Expired, Validation }

public sealed class ExamVerificationDomainException(ExamVerificationError error, string message) : Exception(message)
{
    public ExamVerificationError Error { get; } = error;
}

public partial class ExamFile
{
    public const int VerificationLifetimeHours = 48;
    private readonly List<ExamVerificationDomainEvent> _verificationDomainEvents = [];

    [NotMapped]
    public IReadOnlyList<ExamVerificationDomainEvent> VerificationDomainEvents => _verificationDomainEvents;

    public ExamVerificationStatus GetEffectiveVerificationStatus(DateTimeOffset now) =>
        VerificationStatus == ExamVerificationStatus.Pending && SentAt is { } sentAt &&
        now.UtcDateTime >= sentAt.AddHours(VerificationLifetimeHours)
            ? ExamVerificationStatus.Expired
            : VerificationStatus;

    public void Verify(ExamVerificationActor actor, DateTimeOffset now)
    {
        EnsureActorOwnsFile(actor);
        EnsurePending(now);
        VerificationStatus = ExamVerificationStatus.Verified;
        VerificationDecidedAt = now.UtcDateTime;
        AddedToRecordAt = now.UtcDateTime;
        _verificationDomainEvents.Add(new ExamFileVerified(now.UtcDateTime, Id, SubmissionId,
            Submission.PatientId, Submission.DoctorId, Submission.WorkplaceId, actor));
    }

    public void Reject(ExamVerificationActor actor, bool confirmed, DateTimeOffset now)
    {
        if (!confirmed)
            throw new ExamVerificationDomainException(ExamVerificationError.Validation,
                "Set confirmed to true after the patient confirms this action.");

        EnsureActorOwnsFile(actor);
        EnsurePending(now);
        // Rejected is the existing persisted enum value. The API contract deliberately exposes it as NotAccepted.
        VerificationStatus = ExamVerificationStatus.Rejected;
        VerificationDecidedAt = now.UtcDateTime;
        _verificationDomainEvents.Add(new ExamFileRejected(now.UtcDateTime, Id, SubmissionId,
            Submission.PatientId, Submission.DoctorId, Submission.WorkplaceId, actor));
    }

    public bool ExpireVerification(DateTimeOffset now)
    {
        if (VerificationStatus != ExamVerificationStatus.Pending || SentAt is null ||
            now.UtcDateTime < SentAt.Value.AddHours(VerificationLifetimeHours))
            return false;

        VerificationStatus = ExamVerificationStatus.Expired;
        VerificationDecidedAt = now.UtcDateTime;
        _verificationDomainEvents.Add(new ExamFileVerificationExpired(now.UtcDateTime, Id, SubmissionId,
            Submission.PatientId, Submission.DoctorId, Submission.WorkplaceId));
        return true;
    }

    public IReadOnlyList<ExamVerificationDomainEvent> DequeueVerificationDomainEvents()
    {
        var events = _verificationDomainEvents.ToArray();
        _verificationDomainEvents.Clear();
        return events;
    }

    private void EnsureActorOwnsFile(ExamVerificationActor actor)
    {
        if (Submission is null || actor.PatientId != Submission.PatientId ||
            actor.Role is not (ExamVerificationActorRole.Patient or ExamVerificationActorRole.Guardian) ||
            (actor.Role == ExamVerificationActorRole.Patient && actor.UserId != actor.PatientId))
            throw new ExamVerificationDomainException(ExamVerificationError.Forbidden,
                "The actor is not allowed to verify this exam file.");
    }

    private void EnsurePending(DateTimeOffset now)
    {
        var effective = GetEffectiveVerificationStatus(now);
        if (effective == ExamVerificationStatus.Expired)
            throw new ExamVerificationDomainException(ExamVerificationError.Expired,
                "The verification deadline has passed.");
        if (effective != ExamVerificationStatus.Pending)
            throw new ExamVerificationDomainException(ExamVerificationError.InvalidState,
                "This exam file has already received a final decision.");
    }
}
