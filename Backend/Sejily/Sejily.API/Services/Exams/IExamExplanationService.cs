namespace Sejily.API.Services.Exams;

public enum ExplainOutcome
{
    // No such file for this active account, or not verified: a plain 404, like GET.
    NotFound = 1,

    // The button was not Enabled when the request arrived: 409 EXPLAIN_NOT_AVAILABLE.
    NotAvailable = 2,

    // Another explain call is running for this file: 409 EXPLAIN_IN_PROGRESS.
    InProgress = 3,

    // A technical AI/network/timeout failure: 503, nothing stored, retryable.
    TechnicalFailure = 4,

    // A terminal result (fresh or stored): 200 with the reply body.
    Completed = 5
}

public sealed class ExplainResult
{
    public required ExplainOutcome Outcome { get; init; }

    // Set only for Completed.
    public required DTOs.Exams.ExplainResponse? Response { get; init; }

    // Set for NotAvailable: the reason code the button currently shows.
    public string? NotAvailableReasonCode { get; init; }

    // Set for NotAvailable: the Arabic message the button currently shows.
    public string? NotAvailableMessage { get; init; }
}

public interface IExamExplanationService
{
    Task<ExplainResult> ExplainAsync(int examFileId, int activeUserId, CancellationToken cancellationToken);
}
