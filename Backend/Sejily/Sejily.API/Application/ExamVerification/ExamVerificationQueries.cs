using Microsoft.EntityFrameworkCore;
using Sejily.API.Application.AccessRequests;
using Sejily.API.Data;
using Sejily.API.Models.Entities;
using Sejily.API.Models.Enums.F7Request;

namespace Sejily.API.Application.ExamVerification;

public sealed class ExamVerificationQueries(SejilyDbContext db, IClock clock) : IExamVerificationQueries
{
    public async Task<IncomingExamListResponse> GetIncomingAsync(int patientId, string? search, ExamReportType? type, CancellationToken ct = default)
    {
        var now = clock.UtcNow.UtcDateTime;
        var submissions = await FilterSubmissions(patientId, search, type)
            .Include(s => s.Workplace).Include(s => s.Files)
            .Where(s => s.Files.Any(f => f.VerificationStatus == ExamVerificationStatus.Pending &&
                f.SentAt != null && f.SentAt > now.AddHours(-ExamFile.VerificationLifetimeHours)))
            .OrderByDescending(s => s.SubmittedAt).ToListAsync(ct);
        var items = submissions.Select(s => ToIncoming(s, now)).ToArray();
        return new IncomingExamListResponse(items.Length, items);
    }

    public async Task<IReadOnlyList<ExamRecordResponse>> GetRecordsAsync(int patientId, string? search, ExamReportType? type, CancellationToken ct = default)
    {
        var files = await FilterSubmissions(patientId, search, type).SelectMany(s => s.Files.Select(f => new
        {
            f.Id, f.SubmissionId, s.Workplace.Name, s.ReportType, f.ExamName, f.ProcedureDate, f.AddedToRecordAt, f.VerificationStatus
        })).Where(f => f.VerificationStatus == ExamVerificationStatus.Verified)
          .OrderByDescending(f => f.ProcedureDate).ToListAsync(ct);
        return files.Select(f => new ExamRecordResponse(f.Id, f.SubmissionId, f.Name, f.ReportType.ToString(), f.ExamName,
            f.ProcedureDate, f.AddedToRecordAt!.Value)).ToArray();
    }

    public async Task<ExamVerificationSubmissionResponse?> GetSubmissionAsync(int submissionId, int patientId, CancellationToken ct = default)
    {
        var submission = await db.ExamSubmissions
            .Include(s => s.Workplace)
            .Include(s => s.Doctor)
                .ThenInclude(d => d.User)
            .Include(s => s.Files)
            .SingleOrDefaultAsync(s => s.Id == submissionId && s.PatientId == patientId, ct);
        if (submission is null || submission.SubmittedAt is null) return null;
        var now = clock.UtcNow.UtcDateTime;
        var incoming = ToIncoming(submission, now);
        return new ExamVerificationSubmissionResponse(incoming.SubmissionId, submission.Doctor.User.FullName,
            incoming.CenterName, incoming.Type, incoming.SentAt,
            incoming.VerificationDeadlineUtc, incoming.VerificationExpired,
            submission.Files.Select(f => f.LinkedOrderId).FirstOrDefault(x => x is not null), incoming.Files);
    }

    public async Task<ExamFileDetailsResponse?> GetVerifiedFileAsync(int fileId, int patientId, CancellationToken ct = default)
    {
        var file = await db.ExamFiles.Include(f => f.Submission).ThenInclude(s => s.Workplace)
            .SingleOrDefaultAsync(f => f.Id == fileId && f.Submission.PatientId == patientId, ct);
        if (file is null || file.GetEffectiveVerificationStatus(clock.UtcNow) != ExamVerificationStatus.Verified) return null;
        return new ExamFileDetailsResponse(file.Id, file.SubmissionId, file.Submission.Workplace.Name,
            file.Submission.ReportType.ToString(), file.ExamName, file.ProcedureDate, file.AddedToRecordAt!.Value,
            file.ProcessingStatus.ToString(), file.LinkedOrderId);
    }

    private IQueryable<ExamSubmission> FilterSubmissions(int patientId, string? search, ExamReportType? type)
    {
        var query = db.ExamSubmissions.Where(s => s.PatientId == patientId && s.SubmittedAt != null);
        if (type is not null) query = query.Where(s => s.ReportType == type);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var value = search.Trim();
            query = query.Where(s => EF.Functions.Like(s.Workplace.Name, $"%{value}%") || s.Files.Any(f => EF.Functions.Like(f.ExamName, $"%{value}%")));
        }
        return query;
    }

    private static IncomingExamSubmissionResponse ToIncoming(ExamSubmission submission, DateTime now)
    {
        var sentAt = submission.SubmittedAt!.Value;
        var deadline = sentAt.AddHours(ExamFile.VerificationLifetimeHours);
        var files = submission.Files.OrderBy(f => f.Id).Select(f =>
        {
            var effective = f.GetEffectiveVerificationStatus(new DateTimeOffset(now));
            var pending = effective == ExamVerificationStatus.Pending;
            return new IncomingExamFileResponse(f.Id, f.ExamName, f.ProcedureDate, ExamVerificationService.ToApiStatus(effective), pending, pending);
        }).ToArray();
        return new IncomingExamSubmissionResponse(submission.Id, submission.Workplace.Name, submission.ReportType.ToString(), sentAt,
            deadline, now >= deadline, files);
    }
}
