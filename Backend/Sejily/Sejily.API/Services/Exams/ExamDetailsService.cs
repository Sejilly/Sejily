using Microsoft.EntityFrameworkCore;
using Sejily.API.DTOs.Exams;
using Sejily.API.Models.Enums.F7Request;

namespace Sejily.API.Services.Exams;

public class ExamDetailsService : IExamDetailsService
{
    private readonly Data.SejilyDbContext _db;

    public ExamDetailsService(Data.SejilyDbContext db)
    {
        _db = db;
    }

    public async Task<ExamDetailsResponse?> GetAsync(
        int examFileId, int activeUserId, CancellationToken cancellationToken)
    {
        var file = await _db.ExamFiles
            .AsNoTracking()
            .Include(f => f.Submission).ThenInclude(s => s.Workplace)
            .Include(f => f.RadiologyResult)
            .Include(f => f.Explanation)
            .Where(f => f.Id == examFileId
                        && f.Submission.PatientId == activeUserId
                        && f.VerificationStatus == ExamVerificationStatus.Verified)
            .SingleOrDefaultAsync(cancellationToken);
        if (file is null)
        {
            return null;
        }

        var isLab = file.Submission.ReportType == ExamReportType.Laboratory;
        var isRadiology = file.Submission.ReportType == ExamReportType.Radiology;
        var success = file.ProcessingStatus == ExamProcessingStatus.Success;

        // Grounded rows only, ordered by id (Spec 8.1). Ungrounded rows are never returned.
        var labResults = success && isLab
            ? (await _db.LabObservations
                .AsNoTracking()
                .Where(o => o.ExamFileId == file.Id && o.Grounded)
                .OrderBy(o => o.Id)
                .ToListAsync(cancellationToken))
                .Select(o => new LabResultView
                {
                    ObservationId = o.Id,
                    Name = o.NameOriginal,
                    Value = o.ValueText ?? (o.ValueNumeric.HasValue
                        ? o.ValueNumeric.Value.ToString("0.######", System.Globalization.CultureInfo.InvariantCulture)
                        : string.Empty),
                    Unit = o.UnitOriginal,
                    ReferenceRange = o.RefRangeText,
                    Flag = o.Flag
                })
                .ToList()
            : null;

        var radiology = success && isRadiology && file.RadiologyResult is not null
            ? new RadiologyView
            {
                BodyPart = file.RadiologyResult.BodyPart,
                Impression = file.RadiologyResult.Impression
            }
            : null;

        return new ExamDetailsResponse
        {
            ExamFileId = file.Id,
            ExamType = file.Submission.ReportType,
            ExamName = file.ExamName,
            CenterName = file.Submission.Workplace.Name,
            ProcedureDate = DateOnly.FromDateTime(file.ProcedureDate),
            AddedToRecordAt = file.AddedToRecordAt is { } added
                ? DateTime.SpecifyKind(added, DateTimeKind.Utc)
                : null,
            Processing = new ExamProcessingView
            {
                Status = file.ProcessingStatus == ExamProcessingStatus.NotStarted
                    ? ExamProcessingStatus.Processing
                    : file.ProcessingStatus,
                Message = ProcessingMessage(file.ProcessingStatus)
            },
            LabResults = labResults,
            Radiology = radiology,
            Explanation = BuildExplanation(file.Explanation),
            ExplainButton = ExplainButton(file)
        };
    }

    // The Arabic messages of Flutter contract 2.1; null when Success.
    private static string? ProcessingMessage(ExamProcessingStatus status) => status switch
    {
        ExamProcessingStatus.NotStarted or ExamProcessingStatus.Processing => "جاري تجهيز النتيجة",
        ExamProcessingStatus.Failed => "تعذر استخراج النتيجة",
        ExamProcessingStatus.LowConfidence =>
            "دقة استخراج البيانات من الملف منخفضة، لا يمكن توليد شرح له.",
        _ => null
    };

    private static ExplanationView? BuildExplanation(Models.Entities.ExamExplanation? explanation)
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
    private static List<ExplanationItemView>? ParseItems(string? json)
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
            // A malformed stored payload must not break the details page; the items
            // are skipped and the summary is still shown. B5 validates on insert.
            return [];
        }
    }

    // The button state machine of Spec 8.3, in order. The stored Explainable is used
    // as is (NULL counts as false); the backend never recomputes it (OD-4).
    private static ExplainButtonView ExplainButton(Models.Entities.ExamFile file) =>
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

    private static ExplainButtonView Disabled(string reasonCode, string message) =>
        new() { State = ExplainButtonState.Disabled, ReasonCode = reasonCode, Message = message };
}
