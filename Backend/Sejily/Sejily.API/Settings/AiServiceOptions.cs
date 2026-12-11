namespace Sejily.API.Settings;

/// <summary>
/// Where the AI extraction service lives (Spec 6.1). Both values come from
/// environment variables or user-secrets (section "AiService") - NEVER in
/// appsettings.json and never logged. When either is missing the extraction
/// worker does not start work, logs one warning, and the API keeps running.
/// </summary>
public class AiServiceOptions
{
    public const string SectionName = "AiService";

    /// <summary>Example: "https://ai.internal.sejily". Must be https.</summary>
    public string? BaseUrl { get; set; }

    /// <summary>Sent as the "X-API-Key" header on every call.</summary>
    public string? ApiKey { get; set; }

    /// <summary>True only when both values are present and the base url is https.</summary>
    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(BaseUrl)
        && !string.IsNullOrWhiteSpace(ApiKey)
        && BaseUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase);
}
