using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace Sejily.API.Services.Exams.Ai;

public class AiExtractionClient : IAiExtractionClient
{
    private const string NeutralFileName = "document.pdf";

    private static readonly JsonSerializerOptions ResponseOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    // The explain route speaks snake_case JSON (observation_id, overall_summary),
    // different from the camelCase naming of the C# models.
    private static readonly JsonSerializerOptions ExplainOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        PropertyNameCaseInsensitive = true
    };

    private readonly HttpClient _http;

    public AiExtractionClient(HttpClient http)
    {
        _http = http;
    }

    public async Task<AiStartResponse> StartExtractionAsync(
        byte[] pdfBytes,
        Guid requestId,
        string reportTypeHint,
        string examNameHint,
        string? bodyPartHint,
        CancellationToken cancellationToken = default)
    {
        // The multipart fields of Spec 6.2 - nothing else, and never the patient's
        // original file name (the neutral name below is what the AI service sees).
        using var content = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent(pdfBytes);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        content.Add(fileContent, "file", NeutralFileName);
        content.Add(new StringContent(requestId.ToString("D")), "request_id");
        content.Add(new StringContent(reportTypeHint), "report_type_hint");
        content.Add(new StringContent(examNameHint), "exam_name_hint");
        if (bodyPartHint is not null)
        {
            content.Add(new StringContent(bodyPartHint), "body_part_hint");
        }

        using var response = await _http.PostAsync(
            "v1/documents/extract", content, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);

        AiStartResponse? body;
        try
        {
            body = await response.Content.ReadFromJsonAsync<AiStartResponse>(
                ResponseOptions, cancellationToken);
        }
        catch (JsonException ex)
        {
            throw new AiClientException("INVALID_RESPONSE", ex.Message, retryable: true, (int)response.StatusCode);
        }

        if (body?.JobId is null)
        {
            throw new AiClientException("INVALID_RESPONSE",
                "The 202 reply has no job_id.", retryable: true, (int)response.StatusCode);
        }

        return body;
    }

    public async Task<(AiPollResponse Response, string RawJson)> PollAsync(
        string jobId, CancellationToken cancellationToken = default)
    {
        using var response = await _http.GetAsync(
            $"v1/documents/extract/{Uri.EscapeDataString(jobId)}", cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);

        var rawJson = await response.Content.ReadAsStringAsync(cancellationToken);
        AiPollResponse? body;
        try
        {
            body = JsonSerializer.Deserialize<AiPollResponse>(rawJson, ResponseOptions);
        }
        catch (JsonException ex)
        {
            throw new AiClientException("INVALID_RESPONSE", ex.Message, retryable: true,
                (int)response.StatusCode);
        }

        if (body?.Status is null)
        {
            throw new AiClientException("INVALID_RESPONSE",
                "The poll reply has no status.", retryable: true, (int)response.StatusCode);
        }

        return (body, rawJson);
    }

    public async Task<(AiExplainResponse Response, string RawJson)> ExplainAsync(
        AiExplainRequest request, CancellationToken cancellationToken = default)
    {
        // The snake_case names and types of the AI contract section 6.5.
        using var response = await _http.PostAsJsonAsync(
            "v1/observations/explain", request, ExplainOptions, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);

        var rawJson = await response.Content.ReadAsStringAsync(cancellationToken);
        AiExplainResponse? body;
        try
        {
            body = JsonSerializer.Deserialize<AiExplainResponse>(rawJson, ExplainOptions);
        }
        catch (JsonException ex)
        {
            throw new AiClientException("INVALID_RESPONSE", ex.Message, retryable: true,
                (int)response.StatusCode);
        }

        if (body?.Status is null)
        {
            throw new AiClientException("INVALID_RESPONSE",
                "The explain reply has no status.", retryable: true, (int)response.StatusCode);
        }

        return (body, rawJson);
    }

    // Any non-success status becomes an AiClientException: the retryable flag comes
    // from the body's error object when present, otherwise from OD-1's status rules
    // (POST 429/503 retried, 400/401/413/415 never; treat 5xx as retryable too).
    private static async Task EnsureSuccessAsync(
        HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        string? code = null;
        string? message = null;
        bool? bodyRetryable = null;
        try
        {
            var raw = await response.Content.ReadAsStringAsync(cancellationToken);
            var error = JsonSerializer.Deserialize<AiPollResponse>(raw, ResponseOptions)?.Error;
            if (error is not null)
            {
                code = error.Code;
                message = error.Message;
                bodyRetryable = error.Retryable;
            }
        }
        catch (JsonException)
        {
            // A body that is not the documented error shape: fall back to the status rules.
        }

        var retryable = bodyRetryable ?? response.StatusCode switch
        {
            System.Net.HttpStatusCode.BadRequest or
            System.Net.HttpStatusCode.Unauthorized or
            System.Net.HttpStatusCode.RequestEntityTooLarge or
            System.Net.HttpStatusCode.UnsupportedMediaType => false,
            System.Net.HttpStatusCode.TooManyRequests or
            System.Net.HttpStatusCode.ServiceUnavailable => true,
            _ => (int)response.StatusCode >= 500
        };

        throw new AiClientException(
            code ?? $"HTTP_{(int)response.StatusCode}",
            message ?? "The AI service returned an error without a body.",
            retryable,
            (int)response.StatusCode,
            response.Headers.RetryAfter?.Delta);
    }
}
