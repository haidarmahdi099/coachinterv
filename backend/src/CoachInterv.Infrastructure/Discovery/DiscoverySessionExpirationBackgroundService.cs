
using CoachInterv.Application.Interfaces.Discovery;
using CoachInterv.Domain.Entities;
using CoachInterv.Domain.Enums;
using CoachInterv.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace CoachInterv.Infrastructure.Discovery;

public sealed class DiscoverySessionExpirationBackgroundService
    : BackgroundService
{
    private static readonly TimeSpan CheckInterval =
        TimeSpan.FromSeconds(15);

    private static readonly TimeSpan RetryCooldown =
        TimeSpan.FromMinutes(2);

    private readonly IServiceScopeFactory _scopeFactory;

    private readonly ILogger<DiscoverySessionExpirationBackgroundService>
        _logger;

    public DiscoverySessionExpirationBackgroundService(
        IServiceScopeFactory scopeFactory,
        ILogger<DiscoverySessionExpirationBackgroundService> logger)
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
                    "An error occurred while expiring Discovery sessions.");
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

        var completionService = scope.ServiceProvider
            .GetRequiredService<ICompleteDiscoverySessionService>();

        var now = DateTime.UtcNow;

        var expirationThreshold = now.AddMinutes(
            -DiscoverySession.DurationMinutes);

        var retryThreshold = now.Subtract(RetryCooldown);

        var expiredSessions = await dbContext.DiscoverySessions
            .AsNoTracking()
            .Where(x =>
                x.Status == DiscoverySessionStatus.InProgress &&
                x.StartedAtUtc != null &&
                x.StartedAtUtc <= expirationThreshold &&
                (x.UpdatedAtUtc == null ||
                 x.UpdatedAtUtc <= retryThreshold))
            .Select(x => new
            {
                x.Id,
                x.UserId
            })
            .ToListAsync(cancellationToken);

        foreach (var session in expiredSessions)
        {
            try
            {
                var hasMessages = await dbContext.DiscoveryMessages
                    .AsNoTracking()
                    .AnyAsync(
                        message => message.DiscoverySessionId == session.Id,
                        cancellationToken);

                if (!hasMessages)
                {
                    var failedAtUtc = DateTime.UtcNow;
                    var failedRows = await dbContext.DiscoverySessions
                        .Where(x =>
                            x.Id == session.Id &&
                            x.UserId == session.UserId &&
                            x.Status == DiscoverySessionStatus.InProgress &&
                            x.StartedAtUtc <= expirationThreshold &&
                            !dbContext.DiscoveryMessages.Any(
                                message => message.DiscoverySessionId == x.Id))
                        .ExecuteUpdateAsync(
                            setters => setters
                                .SetProperty(
                                    x => x.Status,
                                    DiscoverySessionStatus.Failed)
                                .SetProperty(
                                    x => x.CompletedAtUtc,
                                    failedAtUtc)
                                .SetProperty(
                                    x => x.UpdatedAtUtc,
                                    failedAtUtc),
                            cancellationToken);

                    if (failedRows > 0)
                    {
                        _logger.LogInformation(
                            "Expired Discovery session {SessionId} was marked failed because it contained no messages.",
                            session.Id);
                    }

                    continue;
                }

                var result = await completionService.CompleteAsync(
                    session.Id,
                    session.UserId,
                    cancellationToken);

                if (result is null)
                {
                    _logger.LogWarning(
                        "Expired Discovery session {SessionId} could not be found.",
                        session.Id);
                }
                else
                {
                    _logger.LogInformation(
                        "Discovery session {SessionId} expired and completed successfully.",
                        session.Id);
                }
            }
            catch (InvalidOperationException exception)
            {
                _logger.LogWarning(
                    exception,
                    "Discovery session {SessionId} could not be completed.",
                    session.Id);

                await DeferRetryAsync(
                    dbContext,
                    session.Id,
                    cancellationToken);
            }
            catch (OperationCanceledException)
                when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                _logger.LogError(
                    exception,
                    "Failed to complete expired Discovery session {SessionId}.",
                    session.Id);

                await DeferRetryAsync(
                    dbContext,
                    session.Id,
                    cancellationToken);
            }
        }
    }

    private static Task<int> DeferRetryAsync(
        CoachIntervDbContext dbContext,
        Guid sessionId,
        CancellationToken cancellationToken)
    {
        // Prevent another extraction attempt immediately.
        return dbContext.DiscoverySessions
            .Where(x =>
                x.Id == sessionId &&
                x.Status == DiscoverySessionStatus.InProgress)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(
                        x => x.UpdatedAtUtc,
                        DateTime.UtcNow),
                cancellationToken);
    }
}
