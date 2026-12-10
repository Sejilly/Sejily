using System.Text.Json.Serialization;

namespace Sejily.API.Services.Exams.Ai;

// The bodies of the AI extraction contract (Spec 6.2, 6.3), bound with the exact
// snake_case names the contract uses. Every reply is parsed case-insensitively
// anyway, so a small casing slip on the AI side cannot break the worker.

public sealed class AiStartResponse
{
    [JsonPropertyName("job_id")]
    public string JobId { get; set; } = null!;

    [JsonPropertyName("request_id")]
    public string? RequestId { get; set; }

    [JsonPropertyName("status")]
    public string? Status { get; set; }

    [JsonPropertyName("contract_version")]
    public string? ContractVersion { get; set; }
}

public sealed class AiPollResponse
{
    [JsonPropertyName("status")]
    public string? Status { get; set; }

    [JsonPropertyName("contract_version")]
    public string? ContractVersion { get; set; }

    [JsonPropertyName("model_version")]
    public string? ModelVersion { get; set; }

    [JsonPropertyName("prompt_version")]
    public string? PromptVersion { get; set; }

    [JsonPropertyName("dictionary_version")]
    public string? DictionaryVersion { get; set; }

    [JsonPropertyName("document")]
    public AiDocument? Document { get; set; }

    [JsonPropertyName("report")]
    public AiReport? Report { get; set; }

    [JsonPropertyName("observations")]
    public List<AiObservation>? Observations { get; set; }

    [JsonPropertyName("radiology")]
    public AiRadiology? Radiology { get; set; }

    [JsonPropertyName("explainable")]
    public bool? Explainable { get; set; }

    [JsonPropertyName("warnings")]
    public List<string>? Warnings { get; set; }

    [JsonPropertyName("error")]
    public AiError? Error { get; set; }
}

public sealed class AiDocument
{
    [JsonPropertyName("pages")]
    public int? Pages { get; set; }

    [JsonPropertyName("language")]
    public string? Language { get; set; }

    [JsonPropertyName("extraction_method")]
    public string? ExtractionMethod { get; set; }

    [JsonPropertyName("raw_text")]
    public string? RawText { get; set; }

    [JsonPropertyName("quality_score")]
    public decimal? QualityScore { get; set; }
}

public sealed class AiReport
{
    [JsonPropertyName("report_type")]
    public string? ReportType { get; set; }

    [JsonPropertyName("report_date")]
    public string? ReportDate { get; set; }

    // Not persisted (no FacilityName column, B1 restriction); parsed so the raw
    // JSON round-trip is exact and the field is visible for support only.
    [JsonPropertyName("facility_name")]
    public string? FacilityName { get; set; }
}

public sealed class AiObservation
{
    [JsonPropertyName("name_original")]
    public string? NameOriginal { get; set; }

    [JsonPropertyName("test_id")]
    public string? TestId { get; set; }

    [JsonPropertyName("value_numeric")]
    public decimal? ValueNumeric { get; set; }

    [JsonPropertyName("value_text")]
    public string? ValueText { get; set; }

    [JsonPropertyName("unit_original")]
    public string? UnitOriginal { get; set; }

    [JsonPropertyName("value_std")]
    public decimal? ValueStd { get; set; }

    [JsonPropertyName("unit_std")]
    public string? UnitStd { get; set; }

    [JsonPropertyName("ref_range_text")]
    public string? RefRangeText { get; set; }

    [JsonPropertyName("ref_low")]
    public decimal? RefLow { get; set; }

    [JsonPropertyName("ref_high")]
    public decimal? RefHigh { get; set; }

    // Arrives lowercase ("low" | "normal" | "high" | "undetermined"); parsed
    // case-insensitively into ObservationFlag.
    [JsonPropertyName("flag")]
    public string? Flag { get; set; }

    [JsonPropertyName("grounded")]
    public bool? Grounded { get; set; }
}

public sealed class AiRadiology
{
    [JsonPropertyName("modality")]
    public string? Modality { get; set; }

    [JsonPropertyName("body_part")]
    public string? BodyPart { get; set; }

    [JsonPropertyName("findings")]
    public string? Findings { get; set; }

    [JsonPropertyName("impression")]
    public string? Impression { get; set; }
}

public sealed class AiError
{
    [JsonPropertyName("code")]
    public string? Code { get; set; }

    [JsonPropertyName("message")]
    public string? Message { get; set; }

    [JsonPropertyName("retryable")]
    public bool? Retryable { get; set; }

    [JsonPropertyName("request_id")]
    public string? RequestId { get; set; }
}

/// <summary>
/// One AI HTTP error (the "error" object of the contract, or an unexpected status).
/// Retryable follows the contract's error table when the body says so; otherwise it
/// follows the status-code rules of OD-1 (POST 429/503 retried, 400/401/413/415 never).
/// </summary>
public sealed class AiClientException : Exception
{
    public AiClientException(string code, string? message, bool retryable, int? statusCode,
        TimeSpan? retryAfter = null)
        : base($"AI service error {code} (HTTP {statusCode?.ToString() ?? "-"}): {message}")
    {
        Code = code;
        Retryable = retryable;
        StatusCode = statusCode;
        RetryAfter = retryAfter;
    }

    public string Code { get; }

    public bool Retryable { get; }

    public int? StatusCode { get; }

    // From the Retry-After header (in seconds), when the service sent one.
    public TimeSpan? RetryAfter { get; }
}
