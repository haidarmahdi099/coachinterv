using CoachInterv.Domain.Enums;
using CoachInterv.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace CoachInterv.Infrastructure.Interviews;

public sealed class InterviewSessionExpirationBackgroundService
    : BackgroundService
{
    private static readonly TimeSpan CheckInterval =
        TimeSpan.FromSeconds(15);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<InterviewSessionExpirationBackgroundService>
        _logger;

    public InterviewSessionExpirationBackgroundService(
        IServiceScopeFactory scopeFactory,
        ILogger<InterviewSessionExpirationBackgroundService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(CheckInterval);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ExpireSessionsAsync(stoppingToken);
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                _logger.LogError(
                    exception,
                    "An error occurred while expiring interview sessions.");
            }

            try
            {
                if (!await timer.WaitForNextTickAsync(stoppingToken))
                    break;
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
        }
    }

    private async Task ExpireSessionsAsync(
        CancellationToken cancellationToken)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<CoachIntervDbContext>();

        var now = DateTime.UtcNow;

        // Sessions are only started when their plan duration is 10 minutes.
        var expirationThreshold = now.AddMinutes(-10);

        var sessions = await dbContext.InterviewSessions
            .Include(x => x.InterviewPlan)
            .Where(x =>
                x.Status == InterviewSessionStatus.InProgress &&
                x.StartedAtUtc != null &&
                x.StartedAtUtc <= expirationThreshold)
            .ToListAsync(cancellationToken);

        var expiredCount = 0;

        foreach (var session in sessions)
        {
            if (session.StartedAtUtc is null)
                continue;

            var expirationTime = session.StartedAtUtc.Value.AddMinutes(
                session.InterviewPlan.EstimatedDurationMinutes);

            if (now < expirationTime)
                continue;

            session.Status = InterviewSessionStatus.Completed;
            session.CompletedAtUtc = expirationTime;
            session.UpdatedAtUtc = now;

            expiredCount++;
        }

        if (expiredCount > 0)
        {
            await dbContext.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "{Count} interview sessions automatically expired.",
                expiredCount);
        }
    }
}
