using Sejily.API.Models.Enums.F7Request;

namespace Sejily.API.Models.Entities;

// The stored explanation of one exam file, one-to-one. A technical failure
// stores nothing, so a missing row means no explanation was produced yet.
public class ExamExplanation
{
    public int ExamFileId { get; set; }

    public Guid AiRequestId { get; set; }

    public string Language { get; set; } = null!;

    public ExamExplanationStatus Status { get; set; }

    // JSON array of { observationId, text } items
    public string? ExplanationsJson { get; set; }

    public string? OverallSummary { get; set; }

    public string? Disclaimer { get; set; }

    public string ContractVersion { get; set; } = null!;

    public string? ModelVersion { get; set; }

    public string? PromptVersion { get; set; }

    // Raw AI reply: stored only, never returned by an API or logged
    public string AiResponseJson { get; set; } = null!;

    public DateTime RespondedAt { get; set; }

    public DateTime? GeneratedAt { get; set; }

    public ExamFile ExamFile { get; set; } = null!;
}
