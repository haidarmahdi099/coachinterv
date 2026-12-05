using CoachInterv.Application.Features.Voice.StartVoiceDiscoverySession;
using CoachInterv.Application.Interfaces.Voice;
using CoachInterv.Domain.Enums;
using CoachInterv.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CoachInterv.Infrastructure.Discovery;

public class StartVoiceDiscoverySessionService
    : IStartVoiceDiscoverySessionService
{
    private readonly CoachIntervDbContext _dbContext;

    public StartVoiceDiscoverySessionService(
        CoachIntervDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<StartVoiceDiscoverySessionResponse?> StartAsync(
        Guid sessionId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        await using var transaction =
            await _dbContext.Database.BeginTransactionAsync(
                cancellationToken);

        var session = await _dbContext.DiscoverySessions
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.Id == sessionId && x.UserId == userId,
                cancellationToken);

        if (session is null)
            return null;

        if (session.Status == DiscoverySessionStatus.InProgress)
        {
            if (session.StartedAtUtc is null || string.IsNullOrWhiteSpace(session.RoomName))
            {
                throw new InvalidOperationException(
                    "The active Discovery session is missing its start time or LiveKit room.");
            }

            var expiresAtUtc = session.StartedAtUtc.Value.AddMinutes(
                Domain.Entities.DiscoverySession.DurationMinutes);
            if (DateTime.UtcNow >= expiresAtUtc)
            {
                throw new InvalidOperationException("The Discovery session has expired.");
            }

            await transaction.CommitAsync(cancellationToken);
            return new StartVoiceDiscoverySessionResponse
            {
                Id = session.Id,
                Status = session.Status.ToString(),
                RoomName = session.RoomName,
                StartedAtUtc = session.StartedAtUtc.Value,
                CreatedAtUtc = session.CreatedAtUtc
            };
        }

        if (session.Status != DiscoverySessionStatus.Created)
        {
            throw new InvalidOperationException(
                "Only discovery sessions with Created status can be started.");
        }

        var startedAtUtc = DateTime.UtcNow;

        var roomName = $"coachinterv-discovery-{sessionId:N}";

        var updatedRows = await _dbContext.DiscoverySessions
            .Where(x =>
                x.Id == sessionId &&
                x.UserId == userId &&
                x.Status == DiscoverySessionStatus.Created)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(
                        x => x.Status,
                        DiscoverySessionStatus.InProgress)
                    .SetProperty(
                        x => x.RoomName,
                        roomName)
                    .SetProperty(
                        x => x.StartedAtUtc,
                        startedAtUtc)
                    .SetProperty(
                        x => x.UpdatedAtUtc,
                        startedAtUtc),
                cancellationToken);

        if (updatedRows != 1)
        {
            throw new InvalidOperationException(
                "The discovery session has already been started or its status has changed.");
        }

        await transaction.CommitAsync(cancellationToken);

        return new StartVoiceDiscoverySessionResponse
        {
            Id = session.Id,
            Status = DiscoverySessionStatus.InProgress.ToString(),
            RoomName = roomName,
            StartedAtUtc = startedAtUtc,
            CreatedAtUtc = session.CreatedAtUtc
        };
    }
}
