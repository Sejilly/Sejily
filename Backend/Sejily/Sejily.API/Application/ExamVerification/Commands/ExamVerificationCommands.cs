namespace Sejily.API.Application.ExamVerification;

// Commands created by the controller from the authenticated request.
public sealed record ExamVerificationActingContext(int UserId, int ActivePatientId, bool IsGuardian);

public sealed record AcceptExamFile(int FileId, ExamVerificationActingContext Actor);

public sealed record RejectExamFile(int FileId, bool Confirmed, ExamVerificationActingContext Actor);
