using Microsoft.EntityFrameworkCore;
using Sejily.API.Data;
using Sejily.API.Models.Entities;
using Sejily.API.Models.Enums.F7Request;

namespace Sejily.API.Application.ExamVerification;

public sealed class ExamVerificationExpiryWorker(IServiceScopeFactory scopeFactory, ILogger<ExamVerificationExpiryWorker> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(15);
    private const int BatchSize = 50;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var services = scope.ServiceProvider;
                var db = services.GetRequiredService<SejilyDbContext>();
                var clock = services.GetRequiredService<Sejily.API.Application.AccessRequests.IClock>();
                var cutoff = clock.UtcNow.UtcDateTime.AddHours(-ExamFile.VerificationLifetimeHours);
                var ids = await db.ExamFiles.AsNoTracking().Where(f => f.VerificationStatus == ExamVerificationStatus.Pending &&
                    f.SentAt != null && f.SentAt <= cutoff).OrderBy(f => f.Id).Select(f => f.Id).Take(BatchSize).ToListAsync(stoppingToken);
                foreach (var id in ids)
                {
                    await using var itemScope = scopeFactory.CreateAsyncScope();
                    try { await itemScope.ServiceProvider.GetRequiredService<ExamVerificationService>().ExpireAsync(id, stoppingToken); }
                    catch (Exception ex) { logger.LogError(ex, "Could not expire verification for exam file {ExamFileId}.", id); }
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex) { logger.LogError(ex, "Exam verification expiry cycle failed."); }
            await Task.Delay(Interval, stoppingToken);
        }
    }
}
