using Sejily.API.DTOs.Exams;
using Sejily.API.Models.Enums.F7Request;

namespace Sejily.API.Services.Exams;

// The explain button state machine and the stored-explanation view, shared by the
// details endpoint (GET) and the explain endpoint (POST) so both always agree.
// The stored Explainable is used as is (NULL counts as false); never recomputed.
public static class ExamExplainViews
{
    public static ExplainButtonView Button(Models.Entities.ExamFile file) =>
        file.ProcessingStatus switch
        {
            ExamProcessingStatus.NotStarted or ExamProcessingStatus.Processing =>
                Disabled("PROCESSING", "جاري تجهيز النتيجة"),
            ExamProcessingStatus.Failed =>
                Disabled("EXTRACTION_FAILED", "تعذر استخراج النتيجة"),
            ExamProcessingStatus.LowConfidence =>
                Disabled("LOW_CONFIDENCE", "دقة استخراج البيانات من الملف منخفضة، لا يمكن توليد شرح له."),
            _ when file.Explainable != true =>
                Disabled("NO_RELIABLE_DATA", "تعذر توليد الشرح لعدم كفاية البيانات، راجع ملف الـ PDF الأصلي."),
            _ when file.Explanation is { Status: ExamExplanationStatus.InsufficientData } =>
                Disabled("INSUFFICIENT_DATA", "تعذر توليد الشرح لعدم كفاية البيانات، راجع ملف الـ PDF الأصلي."),
            _ when file.Explanation is { Status: ExamExplanationStatus.Generated } =>
                new ExplainButtonView { State = ExplainButtonState.Generated, ReasonCode = null, Message = null },
            _ => new ExplainButtonView { State = ExplainButtonState.Enabled, ReasonCode = null, Message = null }
        };

    public static ExplanationView? Explanation(Models.Entities.ExamExplanation? explanation)
    {
        if (explanation is null)
        {
            return null;
        }

        if (explanation.Status == ExamExplanationStatus.InsufficientData)
        {
            // The contract returns only the status; the button carries the message.
            return new ExplanationView
            {
                Status = ExamExplanationStatus.InsufficientData,
                Items = null,
                OverallSummary = null,
                Disclaimer = null,
                GeneratedAt = null
            };
        }

        return new ExplanationView
        {
            Status = ExamExplanationStatus.Generated,
            Items = ParseItems(explanation.ExplanationsJson),
            OverallSummary = explanation.OverallSummary,
            Disclaimer = explanation.Disclaimer,
            GeneratedAt = explanation.GeneratedAt is { } at
                ? DateTime.SpecifyKind(at, DateTimeKind.Utc)
                : null
        };
    }

    // ExplanationsJson is the array of { observationId, text } stored by the explain workflow.
    public static List<ExplanationItemView>? ParseItems(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return [];
        }

        try
        {
            // The stored payload is written in camelCase ("observationId"), so the
            // property names must match case-insensitively.
            return System.Text.Json.JsonSerializer.Deserialize<List<ExplanationItemView>>(json,
                new System.Text.Json.JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });
        }
        catch (System.Text.Json.JsonException)
        {
            // A malformed stored payload must not break the page; the items are
            // skipped and the summary is still shown. The explain workflow validates
            // before insert.
            return [];
        }
    }

    private static ExplainButtonView Disabled(string reasonCode, string message) =>
        new() { State = ExplainButtonState.Disabled, ReasonCode = reasonCode, Message = message };
}
