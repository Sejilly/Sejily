using Microsoft.EntityFrameworkCore;
using Sejily.API.Application.AccessRequests;
using Sejily.API.Data;
using Sejily.API.Services.Notifications;

namespace Sejily.API.Application.ExamVerification;

/// <summary>
/// Delivers committed F7 notification intents. Each item has its own transaction, so a transient
/// notification failure never rolls back a confirmed submission and is retried in a later cycle.
/// </summary>
public sealed class ExamNotificationOutboxDispatcher(
    IServiceScopeFactory scopeFactory,
    ILogger<ExamNotificationOutboxDispatcher> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(10);
    private const int BatchSize = 50;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await DispatchBatchAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "The exam notification outbox cycle failed.");
            }

            await Task.Delay(Interval, stoppingToken);
        }
    }

    private async Task DispatchBatchAsync(CancellationToken ct)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<SejilyDbContext>();
        var ids = await db.ExamNotificationOutbox.AsNoTracking()
            .Where(x => x.ProcessedAt == null)
            .OrderBy(x => x.OccurredAt)
            .Select(x => x.OutboxId)
            .Take(BatchSize)
            .ToListAsync(ct);

        foreach (var id in ids)
        {
            ct.ThrowIfCancellationRequested();
            await DispatchOneAsync(id, ct);
        }
    }

    private async Task DispatchOneAsync(Guid outboxId, CancellationToken ct)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var services = scope.ServiceProvider;
        var db = services.GetRequiredService<SejilyDbContext>();
        var notifications = services.GetRequiredService<INotificationService>();
        var clock = services.GetRequiredService<IClock>();
        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        try
        {
            var item = await db.ExamNotificationOutbox.SingleOrDefaultAsync(x => x.OutboxId == outboxId, ct);
            if (item is null || item.ProcessedAt is not null)
            {
                await transaction.CommitAsync(ct);
                return;
            }

            await notifications.NotifyAsync(
                item.Type,
                item.RecipientUserId,
                item.SubjectPatientId,
                requestId: null,
                sourceOutboxId: item.OutboxId,
                submissionId: item.SubmissionId,
                examFileId: item.ExamFileId,
                cancellationToken: ct);
            item.ProcessedAt = clock.UtcNow.UtcDateTime;
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            await transaction.RollbackAsync(ct);
            logger.LogDebug(ex, "Concurrent delivery of exam notification outbox item {OutboxId}.", outboxId);
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync(ct);
            logger.LogError(ex, "Exam notification outbox item {OutboxId} will be retried.", outboxId);
        }
    }
}
