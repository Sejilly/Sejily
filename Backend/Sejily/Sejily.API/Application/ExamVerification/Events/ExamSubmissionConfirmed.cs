namespace Sejily.API.Application.ExamVerification;

/// <summary>Integration event representing a submission confirmed by the F7.3 workflow.</summary>
public sealed record ExamSubmissionConfirmed(int SubmissionId, DateTime OccurredAt);
