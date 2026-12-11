namespace Sejily.API.Settings;

/// <summary>
/// Every time constant of the F7 extraction workflow (Spec 10), read from the
/// "ExamProcessing" section. None hard-coded: the owner may change any of them
/// in configuration without code changes. Contract-derived values (PollInterval,
/// AttemptTimeout, ExplainTimeout) keep the AI contract's defaults.
/// </summary>
public class ExamProcessingOptions
{
    public const string SectionName = "ExamProcessing";

    /// <summary>How often the worker scans for candidate files (seconds).</summary>
    public int ScanIntervalSeconds { get; set; } = 5;

    /// <summary>How many candidate files one scan picks up.</summary>
    public int BatchSize { get; set; } = 10;

    /// <summary>How many files are processed at the same time.</summary>
    public int MaxParallel { get; set; } = 2;

    /// <summary>Pause between two polls of the same job (AI contract).</summary>
    public int PollIntervalSeconds { get; set; } = 2;

    /// <summary>One attempt (submit + polls) may take at most this long (AI contract); a timeout is a failed attempt.</summary>
    public int AttemptTimeoutSeconds { get; set; } = 90;

    /// <summary>Retries after the first attempt (SRS: max 2 retries = 3 attempts).</summary>
    public int MaxRetries { get; set; } = 2;

    /// <summary>Seconds to wait before the 2nd, then the 3rd attempt (the last value is reused after that).</summary>
    public int[] RetryBackoffSeconds { get; set; } = [5, 15];

    /// <summary>Retries for network errors, 429/503 on submit and a lost job. Separate from MaxRetries.</summary>
    public int MaxTransientRetries { get; set; } = 5;

    /// <summary>The longest wait we accept from a Retry-After header (seconds).</summary>
    public int MaxRetryAfterSeconds { get; set; } = 60;

    /// <summary>The most observations sent in one explain request (AI contract limit).</summary>
    public int ExplainMaxObservations { get; set; } = 100;

    /// <summary>Timeout of the explain call of B5 (AI contract).</summary>
    public int ExplainTimeoutSeconds { get; set; } = 60;

    /// <summary>How long an explanation claim may sit before it can be stolen again (seconds).</summary>
    public int ExplainClaimStaleSeconds { get; set; } = 120;

    /// <summary>Language the explain endpoint asks for (default "ar").</summary>
    public string ExplanationLanguage { get; set; } = "ar";
}
