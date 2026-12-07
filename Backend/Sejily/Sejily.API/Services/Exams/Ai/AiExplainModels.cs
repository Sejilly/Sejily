namespace Sejily.API.Services.Exams.Ai;

// The request body of POST /v1/observations/explain (AI contract section 6.5).
// observation_id goes out as the contract's string form ("obs_{id}") built from the
// persisted integer LabObservation.Id; the answer must return the same value, and the
// service maps it back to the integer. Radiology reports send an empty observations
// list and the radiology object instead.
public sealed class AiExplainRequest
{
    public Guid RequestId { get; set; }

    public string Language { get; set; } = "ar";

    public string ReportType { get; set; } = null!;

    public List<AiExplainObservation> Observations { get; set; } = [];

    public AiExplainRadiology? Radiology { get; set; }
}

public sealed class AiExplainObservation
{
    public string? TestId { get; set; }

    // The contract's string form of the persisted integer id, "obs_{id}".
    public string ObservationId { get; set; } = null!;

    public string Name { get; set; } = null!;

    // The report's value: the number when present, otherwise the text value.
    public object? Value { get; set; }

    public string? Unit { get; set; }

    public string? RefRangeText { get; set; }

    public string Flag { get; set; } = null!;
}

public sealed class AiExplainRadiology
{
    public string? BodyPart { get; set; }

    public string? Findings { get; set; }

    public string? Impression { get; set; }
}

// The reply body. status is "ok" or "insufficient_data"; a technical failure is an
// HTTP error and never reaches this shape.
public sealed class AiExplainResponse
{
    public Guid? RequestId { get; set; }

    public string? Status { get; set; }

    public List<AiExplainItem>? Explanations { get; set; }

    public string? OverallSummary { get; set; }

    public string? Disclaimer { get; set; }

    public string? Message { get; set; }

    public string? ContractVersion { get; set; }

    public string? ModelVersion { get; set; }

    public string? PromptVersion { get; set; }
}

public sealed class AiExplainItem
{
    // The contract returns the same string the request sent ("obs_{id}").
    public string? ObservationId { get; set; }

    public string? Text { get; set; }
}
