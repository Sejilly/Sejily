using Microsoft.EntityFrameworkCore;
using Sejily.API.Application.AccessRequests;
using Sejily.API.Data;
using Sejily.API.Models.Entities;
using Sejily.API.Models.Enums.AuditLog;
using Sejily.API.Models.Enums.F7Request;
using Sejily.API.Services.Audit;

namespace Sejily.API.Application.ExamVerification;

public sealed class ExamVerificationService(
    SejilyDbContext db,
    IGuardianshipService guardianship,
    IClock clock,
    IExamAuditWriter audit,
    Sejily.API.Services.Notifications.IExamNotificationService notifications,
    IExamFileProcessingTrigger processingTrigger)
{
    public Task AcceptAsync(AcceptExamFile command, CancellationToken ct = default) =>
        ExecuteAsync(command.FileId, command.Actor, (file, actor, now) => file.Verify(actor, now), ct);

    public Task RejectAsync(RejectExamFile command, CancellationToken ct = default) =>
        ExecuteAsync(command.FileId, command.Actor, (file, actor, now) => file.Reject(actor, command.Confirmed, now), ct);

    public async Task ExpireAsync(int fileId, CancellationToken ct = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        try
        {
            var file = await LoadFileAsync(fileId, ct) ?? throw NotFound();
            if (!file.ExpireVerification(clock.UtcNow)) { await transaction.CommitAsync(ct); return; }
            await PublishEventsAsync(file, file.DequeueVerificationDomainEvents(), ct);
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
        }
        catch (DbUpdateConcurrencyException ex) { await transaction.RollbackAsync(ct); throw Conflict(ex); }
        catch { await transaction.RollbackAsync(ct); throw; }
    }

    private async Task ExecuteAsync(int fileId, ExamVerificationActingContext context,
        Action<ExamFile, ExamVerificationActor, DateTimeOffset> transition, CancellationToken ct)
    {
        bool verified;
        await using (var transaction = await db.Database.BeginTransactionAsync(ct))
        {
            try
            {
                var file = await LoadFileAsync(fileId, ct) ?? throw NotFound();
                var actor = await ResolveActorAsync(context, file.Submission.PatientId, ct);
                transition(file, actor, clock.UtcNow);
                var events = file.DequeueVerificationDomainEvents();
                verified = events.OfType<ExamFileVerified>().Any();
                await PublishEventsAsync(file, events, ct);
                await db.SaveChangesAsync(ct);
                await transaction.CommitAsync(ct);
            }
            catch (ExamVerificationDomainException ex) { await transaction.RollbackAsync(ct); throw Map(ex); }
            catch (DbUpdateConcurrencyException ex) { await transaction.RollbackAsync(ct); throw Conflict(ex); }
            catch { await transaction.RollbackAsync(ct); throw; }
        }

        // Side effect only after the DB decision has committed. The default is intentionally a no-op.
        if (verified)
            await processingTrigger.OnFileVerifiedAsync(fileId, ct);
    }

    private Task<ExamFile?> LoadFileAsync(int fileId, CancellationToken ct) => db.ExamFiles
        .Include(f => f.Submission).SingleOrDefaultAsync(f => f.Id == fileId, ct);

    private async Task<ExamVerificationActor> ResolveActorAsync(ExamVerificationActingContext context, int patientId, CancellationToken ct)
    {
        if (context.ActivePatientId != patientId) throw new ExamVerificationUseCaseException(ExamVerificationUseCaseError.NotFound, "Exam file was not found.");
        if (!context.IsGuardian && context.UserId == patientId)
            return new ExamVerificationActor(context.UserId, ExamVerificationActorRole.Patient, patientId);
        if (context.IsGuardian && await guardianship.IsVerifiedGuardianAsync(context.UserId, patientId, ct))
            return new ExamVerificationActor(context.UserId, ExamVerificationActorRole.Guardian, patientId);
        throw new ExamVerificationUseCaseException(ExamVerificationUseCaseError.Forbidden, "The actor is not allowed to act for this patient.");
    }

    private async Task PublishEventsAsync(ExamFile file, IReadOnlyList<ExamVerificationDomainEvent> events, CancellationToken ct)
    {
        foreach (var e in events)
        {
            var action = e switch
            {
                ExamFileVerified => AuditAction.ExamFileVerified,
                ExamFileRejected => AuditAction.ExamFileRejected,
                ExamFileVerificationExpired => AuditAction.ExamFileVerificationExpired,
                _ => throw new InvalidOperationException($"Unhandled event {e.GetType().Name}")
            };
            audit.Add(action, file.Id, e.PatientId, e.WorkplaceId, e.Actor?.UserId,
                new { status = ToApiStatus(file.VerificationStatus), actorRole = e.Actor?.Role.ToString() ?? "System", onBehalfOfPatient = e.Actor?.Role == ExamVerificationActorRole.Guardian });
            if (e is ExamFileRejected)
                await notifications.NotifyFileRejectedAsync(file.Id, ct);
            else if (e is ExamFileVerificationExpired)
                await notifications.NotifyVerificationExpiredAsync(file.Id, ct);
        }
    }

    internal static string ToApiStatus(ExamVerificationStatus status) => status switch
    {
        ExamVerificationStatus.Rejected => "NotAccepted",
        _ => status.ToString()
    };

    private static ExamVerificationUseCaseException Map(ExamVerificationDomainException ex) => new(ex.Error switch
    {
        ExamVerificationError.Forbidden => ExamVerificationUseCaseError.Forbidden,
        ExamVerificationError.Expired => ExamVerificationUseCaseError.Expired,
        ExamVerificationError.Validation => ExamVerificationUseCaseError.Validation,
        _ => ExamVerificationUseCaseError.InvalidState
    }, ex.Message, ex);
    private static ExamVerificationUseCaseException NotFound() => new(ExamVerificationUseCaseError.NotFound, "Exam file was not found.");
    private static ExamVerificationUseCaseException Conflict(Exception ex) => new(ExamVerificationUseCaseError.Conflict, "The exam file changed during this operation. Reload it and try again.", ex);
}
