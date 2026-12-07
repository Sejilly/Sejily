namespace Sejily.API.Services.Exams.Ai;

/// <summary>
/// The two AI extraction calls (Spec 6.2, 6.3). One PDF per job. The typed client
/// sends the API key header and the neutral file name; the worker owns the polling
/// loop and the attempt window. Every HTTP error throws AiClientException; network
/// errors surface as HttpRequestException. The reply body of the last poll is
/// returned with its raw JSON, because AiExtractionResponseJson must hold the full
/// body exactly as it arrived (even for low_confidence and failed).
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
}
