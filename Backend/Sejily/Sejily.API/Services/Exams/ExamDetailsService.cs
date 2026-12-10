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
            LinkedOrderId = file.LinkedOrderId,
            // Orders do not exist yet, so there is no doctor name to return.
            LinkedOrderDoctorName = null,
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

    // The view building and the button state machine are shared with the explain
    // endpoint (ExamExplainViews), so GET and POST always agree.
    private static ExplanationView? BuildExplanation(Models.Entities.ExamExplanation? explanation) =>
        ExamExplainViews.Explanation(explanation);

    private static List<ExplanationItemView>? ParseItems(string? json) =>
        ExamExplainViews.ParseItems(json);

    private static ExplainButtonView ExplainButton(Models.Entities.ExamFile file) =>
        ExamExplainViews.Button(file);
}
