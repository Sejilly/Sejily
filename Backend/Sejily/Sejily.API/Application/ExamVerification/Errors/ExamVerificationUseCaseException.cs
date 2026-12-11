namespace Sejily.API.Application.ExamVerification;

// Use-case failures mapped by the controller to HTTP Problem Details.
public enum ExamVerificationUseCaseError
{
    NotFound,
    Forbidden,
    InvalidState,
    Expired,
    Validation,
    Conflict
}

public sealed class ExamVerificationUseCaseException(
    ExamVerificationUseCaseError error,
    string message,
    Exception? inner = null) : Exception(message, inner)
{
    public ExamVerificationUseCaseError Error { get; } = error;
}
