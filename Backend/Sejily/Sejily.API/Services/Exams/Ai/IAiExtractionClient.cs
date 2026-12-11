namespace Sejily.API.Services.Exams.Ai;

/// <summary>
/// The AI service calls of F7. One PDF per extraction job; one explain call per exam
/// file. Every HTTP error throws AiClientException; network errors surface as
/// HttpRequestException.
/// </summary>
public interface IAiExtractionClient
{
    /// <summary>POST /v1/documents/extract. Returns the 202 body.</summary>
    Task<AiStartResponse> StartExtractionAsync(
        byte[] pdfBytes,
        Guid requestId,
        string reportTypeHint,
        string examNameHint,
        string? bodyPartHint,
        CancellationToken cancellationToken = default);

    /// <summary>GET /v1/documents/extract/{jobId}. Returns the body with its raw JSON.</summary>
    Task<(AiPollResponse Response, string RawJson)> PollAsync(
        string jobId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// POST /v1/observations/explain. Sends the persisted integer observation ids in the
    /// contract's string form and returns the body with its raw JSON (stored, never returned).
    /// </summary>
    Task<(AiExplainResponse Response, string RawJson)> ExplainAsync(
        AiExplainRequest request,
        CancellationToken cancellationToken = default);
}
