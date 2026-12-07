using Sejily.API.Models.Enums.AuditLog;

namespace Sejily.API.Services.Audit;

/// <summary>
/// Writes audit rows for exam processing and explanation events. The rows have no access
/// request (RequestId is null) and carry the exam file's correlation id, so every event of
/// one file can be traced together. Like IAuditService, it never saves: the row is saved
/// with the caller's own change, inside the caller's transaction.
/// Details must hold ids and codes only: no names, national ids or text from the document.
/// </summary>
public interface IExamAuditWriter
{
    void Add(
        AuditAction action,
        int examFileId,
        int subjectPatientId,
        int? workplaceId = null,
        int? actorUserId = null,
        object? details = null);
}
