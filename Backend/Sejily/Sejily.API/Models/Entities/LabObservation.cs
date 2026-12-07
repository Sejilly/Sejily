using Sejily.API.Models.Enums.F7Request;

namespace Sejily.API.Models.Entities;

// One result row of a laboratory exam file. The id is the stable id the app
// calls observationId and the AI service receives as a string.
public class LabObservation
{
    public int Id { get; set; }

    public int ExamFileId { get; set; }

    // Copied from the submission when the file is processed; no foreign key
    public int PatientId { get; set; }

    // Dictionary id of the test; null when the test is not in the dictionary
    public string? TestId { get; set; }

    public string NameOriginal { get; set; } = null!;

    public decimal? ValueNumeric { get; set; }

    // Text value for results like "Negative"
    public string? ValueText { get; set; }

    public string? UnitOriginal { get; set; }

    public decimal? ValueStd { get; set; }

    public string? UnitStd { get; set; }

    // The reference range exactly as written in the report ("12 - 16", "< 200")
    public string? RefRangeText { get; set; }

    public decimal? RefLow { get; set; }

    public decimal? RefHigh { get; set; }

    public ObservationFlag Flag { get; set; }

    // Calendar date of the procedure; not a moment in time
    public DateTime EffectiveDate { get; set; }

    // True when the value exists literally in the report text
    public bool Grounded { get; set; }

    public ExamFile ExamFile { get; set; } = null!;
}
