using Sejily.API.Models.Enums.F7Request;

namespace Sejily.API.DTOs.Exams;

// The exam details page, exactly the shape of the Flutter contract section 2.
// Every enum is serialized as its name (JsonStringEnumConverter in Program.cs),
// so the app sees "Laboratory", "Processing", "Low", "Generated", ...
// What is deliberately NOT here: OCR text, warnings, raw AI JSON, findings,
// ungrounded observation rows - stored only, never returned.

public sealed class ExamDetailsResponse
{
    public required int ExamFileId { get; init; }

    public required ExamReportType ExamType { get; init; }

    public required string ExamName { get; init; }

    public required string CenterName { get; init; }

    // Date only ("2026-09-20"); the procedure date written in the report.
    public required DateOnly ProcedureDate { get; init; }

    public required DateTime? AddedToRecordAt { get; init; }


    // The linked medical order and its doctor. Both are null when the file has no linked order.
    public required int? LinkedOrderId { get; init; }

    public required string? LinkedOrderDoctorName { get; init; }

    public required ExamProcessingView Processing { get; init; }

    // Only when Success and a laboratory report; otherwise null.
    public required List<LabResultView>? LabResults { get; init; }

    // Only when Success and a radiology report; otherwise null.
    public required RadiologyView? Radiology { get; init; }

    // Null when no explanation was stored; only the status for InsufficientData.
    public required ExplanationView? Explanation { get; init; }

    public required ExplainButtonView ExplainButton { get; init; }
}

public sealed class ExamProcessingView
{
    // NotStarted is shown to the app as Processing (the job will pick the file up).
    public required ExamProcessingStatus Status { get; init; }

    // The Arabic message of Flutter contract 2.1; null when Success.
    public required string? Message { get; init; }
}

public sealed class LabResultView
{
    // The stable id of the observation row (used again by the explain endpoint).
    public required int ObservationId { get; init; }

    public required string Name { get; init; }

    // Ready to display: the text value ("Negative") or the formatted number.
    public required string Value { get; init; }

    public required string? Unit { get; init; }

    // The reference range exactly as written in the report; can be null.
    public required string? ReferenceRange { get; init; }

    public required ObservationFlag Flag { get; init; }
}

public sealed class RadiologyView
{
    public required string? BodyPart { get; init; }

    public required string? Impression { get; init; }
}

public sealed class ExplanationView
{
    public required ExamExplanationStatus Status { get; init; }

    // Set only when Generated; empty for radiology (the summary carries it all).
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public required List<ExplanationItemView>? Items { get; init; }

    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public required string? OverallSummary { get; init; }

    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public required string? Disclaimer { get; init; }

    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public required DateTime? GeneratedAt { get; init; }
}

public sealed class ExplanationItemView
{
    public required int ObservationId { get; init; }

    public required string Text { get; init; }
}

// The backend decides; the Flutter app only displays (Flutter contract 3).
public sealed class ExplainButtonView
{
    public required ExplainButtonState State { get; init; }

    // Set only when Disabled: PROCESSING, EXTRACTION_FAILED, LOW_CONFIDENCE,
    // NO_RELIABLE_DATA, INSUFFICIENT_DATA.
    public required string? ReasonCode { get; init; }

    // The Arabic message of the contract table; null when Enabled/Generated.
    public required string? Message { get; init; }
}

public enum ExplainButtonState
{
    Disabled = 1,
    Enabled = 2,
    Generated = 3
}
