
using CoachInterv.Application.Features.Discovery.CancelSession;
using CoachInterv.Application.Interfaces.Discovery;
using CoachInterv.Domain.Entities;
using CoachInterv.Domain.Enums;
using CoachInterv.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CoachInterv.Infrastructure.Discovery;

public class CancelDiscoverySessionService
    : ICancelDiscoverySessionService
{
    private readonly CoachIntervDbContext _dbContext;
    private readonly ICompleteDiscoverySessionService _completeService;

    public CancelDiscoverySessionService(
        CoachIntervDbContext dbContext,
        ICompleteDiscoverySessionService completeService)
    {
        _dbContext = dbContext;
        _completeService = completeService;
    }

    public async Task<CancelDiscoverySessionResponse?> CancelAsync(
        Guid sessionId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var session = await _dbContext.DiscoverySessions
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.Id == sessionId &&
                     x.UserId == userId,
                cancellationToken);

        if (session is null)
            return null;

        var updatedAtUtc = DateTime.UtcNow;

        if (session.Status == DiscoverySessionStatus.Created)
        {
            var updatedRows = await _dbContext.DiscoverySessions
                .Where(x =>
                    x.Id == sessionId &&
                    x.UserId == userId &&
                    x.Status == DiscoverySessionStatus.Created)
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(
                            x => x.Status,
                            DiscoverySessionStatus.Cancelled)
                        .SetProperty(
                            x => x.UpdatedAtUtc,
                            updatedAtUtc),
                    cancellationToken);

            if (updatedRows != 1)
            {
                throw new InvalidOperationException(
                    "The discovery session status has changed.");
            }

            return MapResponse(session, DiscoverySessionStatus.Cancelled);
        }

        if (session.Status != DiscoverySessionStatus.InProgress)
        {
            throw new InvalidOperationException(
                "Only discovery sessions with Created or InProgress status can be cancelled.");
        }

        if (session.StartedAtUtc is null)
        {
            throw new InvalidOperationException(
                "The discovery session has no start timestamp.");
        }

        var expirationTime = session.StartedAtUtc.Value.AddMinutes(
            DiscoverySession.DurationMinutes);

        // An expired session must be completed and extracted,
        // not cancelled.
        if (updatedAtUtc >= expirationTime)
        {
            await _completeService.CompleteAsync(
                sessionId,
                userId,
                cancellationToken);

            throw new InvalidOperationException(
                "The discovery session has expired and has been completed. It cannot be cancelled.");
        }

        // Cancel only if the session is still within its time limit.
        var updatedRowsForActiveSession = await _dbContext.DiscoverySessions
            .Where(x =>
                x.Id == sessionId &&
                x.UserId == userId &&
                x.Status == DiscoverySessionStatus.InProgress &&
                x.StartedAtUtc > updatedAtUtc.AddMinutes(
                    -DiscoverySession.DurationMinutes))
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(
                        x => x.Status,
                        DiscoverySessionStatus.Cancelled)
                    .SetProperty(
                        x => x.UpdatedAtUtc,
                        updatedAtUtc),
                cancellationToken);

        if (updatedRowsForActiveSession != 1)
        {
            // Check whether the deadline passed while the cancellation
            // operation was being processed.
            var latestSession = await _dbContext.DiscoverySessions
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    x => x.Id == sessionId &&
                         x.UserId == userId,
                    cancellationToken);

            if (latestSession?.Status == DiscoverySessionStatus.InProgress &&
                latestSession.StartedAtUtc.HasValue &&
                DateTime.UtcNow >= latestSession.StartedAtUtc.Value.AddMinutes(
                    DiscoverySession.DurationMinutes))
            {
                await _completeService.CompleteAsync(
                    sessionId,
                    userId,
                    cancellationToken);

                throw new InvalidOperationException(
                    "The discovery session has expired and has been completed. It cannot be cancelled.");
            }

            throw new InvalidOperationException(
                "The discovery session status has changed.");
        }

        return MapResponse(session, DiscoverySessionStatus.Cancelled);
    }

    private static CancelDiscoverySessionResponse MapResponse(
        Domain.Entities.DiscoverySession session,
        DiscoverySessionStatus status)
    {
        return new CancelDiscoverySessionResponse
        {
            Id = session.Id,
            Status = status.ToString(),
            StartedAtUtc = session.StartedAtUtc,
            CompletedAtUtc = session.CompletedAtUtc,
            CreatedAtUtc = session.CreatedAtUtc
        };
    }
}
