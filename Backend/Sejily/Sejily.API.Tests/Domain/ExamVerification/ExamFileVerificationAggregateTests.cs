using Sejily.API.Models.Entities;
using Sejily.API.Models.Enums.F7Request;
using Xunit;

namespace Sejily.API.Tests.Domain.ExamVerification;

public sealed class ExamFileVerificationAggregateTests
{
    private static readonly DateTimeOffset SentAt = new(2026, 12, 7, 8, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Verify_before_deadline_adds_file_to_record_and_emits_event()
    {
        var file = PendingFile();
        file.Verify(new ExamVerificationActor(20, ExamVerificationActorRole.Patient, 20), SentAt.AddHours(47).AddMinutes(59));
        Assert.Equal(ExamVerificationStatus.Verified, file.VerificationStatus);
        Assert.NotNull(file.AddedToRecordAt);
        Assert.Single(file.VerificationDomainEvents, e => e is ExamFileVerified);
    }

    [Fact]
    public void Decision_after_deadline_is_expired_without_mutating_stored_state()
    {
        var file = PendingFile();
        var ex = Assert.Throws<ExamVerificationDomainException>(() =>
            file.Verify(new ExamVerificationActor(20, ExamVerificationActorRole.Patient, 20), SentAt.AddHours(48).AddMinutes(1)));
        Assert.Equal(ExamVerificationError.Expired, ex.Error);
        Assert.Equal(ExamVerificationStatus.Pending, file.VerificationStatus);
    }

    [Fact]
    public void Reject_requires_confirmation_and_is_final()
    {
        var file = PendingFile();
        Assert.Equal(ExamVerificationError.Validation, Assert.Throws<ExamVerificationDomainException>(() =>
            file.Reject(new ExamVerificationActor(20, ExamVerificationActorRole.Patient, 20), false, SentAt.AddHours(1))).Error);
        file.Reject(new ExamVerificationActor(20, ExamVerificationActorRole.Patient, 20), true, SentAt.AddHours(1));
        Assert.Equal(ExamVerificationStatus.Rejected, file.VerificationStatus);
        Assert.Equal(ExamVerificationError.InvalidState, Assert.Throws<ExamVerificationDomainException>(() =>
            file.Verify(new ExamVerificationActor(20, ExamVerificationActorRole.Patient, 20), SentAt.AddHours(2))).Error);
    }

    [Fact]
    public void Expiry_is_idempotent_and_does_not_change_final_files()
    {
        var pending = PendingFile();
        Assert.True(pending.ExpireVerification(SentAt.AddHours(48)));
        Assert.False(pending.ExpireVerification(SentAt.AddHours(49)));
        var verified = PendingFile();
        verified.Verify(new ExamVerificationActor(20, ExamVerificationActorRole.Patient, 20), SentAt.AddHours(1));
        Assert.False(verified.ExpireVerification(SentAt.AddHours(49)));
    }

    [Fact]
    public void File_decisions_are_independent_within_one_submission()
    {
        var first = PendingFile();
        var second = PendingFile();
        second.Id = 2;
        first.Verify(new ExamVerificationActor(20, ExamVerificationActorRole.Patient, 20), SentAt.AddHours(1));
        second.Reject(new ExamVerificationActor(20, ExamVerificationActorRole.Patient, 20), true, SentAt.AddHours(1));
        Assert.Equal(ExamVerificationStatus.Verified, first.VerificationStatus);
        Assert.Equal(ExamVerificationStatus.Rejected, second.VerificationStatus);
    }

    private static ExamFile PendingFile() => new()
    {
        Id = 1, SubmissionId = 10, SentAt = SentAt.UtcDateTime, VerificationStatus = ExamVerificationStatus.Pending,
        Submission = new ExamSubmission { Id = 10, PatientId = 20, DoctorId = 30, WorkplaceId = 40 }
    };
}
