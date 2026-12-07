namespace Sejily.API.Models.Entities;

// One-to-one with an exam file; exists only for radiology reports.
public class RadiologyResult
{
    public int ExamFileId { get; set; }

    public string? Modality { get; set; }

    public string? BodyPart { get; set; }

    // Literal report text, stored only; never returned by a patient API
    public string? Findings { get; set; }

    public string? Impression { get; set; }

    public ExamFile ExamFile { get; set; } = null!;
}
