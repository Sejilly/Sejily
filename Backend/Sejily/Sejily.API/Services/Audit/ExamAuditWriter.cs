using Sejily.API.Models.Enums.AuditLog;

namespace Sejily.API.Services.Audit;

public class ExamAuditWriter : IExamAuditWriter
{
    private readonly IAuditService _audit;

    public ExamAuditWriter(IAuditService audit)
    {
        _audit = audit;
    }

    public void Add(
        AuditAction action,
        int examFileId,
        int subjectPatientId,
        int? workplaceId = null,
        int? actorUserId = null,
        object? details = null) =>
        _audit.Add(new AuditEntry(
            action,
            RequestId: null,
            subjectPatientId,
            EntityType: "ExamFile",
            examFileId,
            WorkplaceId: workplaceId,
            ActorUserId: actorUserId,
            Details: details,
            CorrelationId: ExamCorrelation.ForFile(examFileId)));
}
