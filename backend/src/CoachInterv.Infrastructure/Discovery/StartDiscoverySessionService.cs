
using CoachInterv.Application.Features.Discovery.StartSession;
using CoachInterv.Application.Interfaces.Discovery;
using CoachInterv.Domain.Entities;
using CoachInterv.Domain.Enums;
using CoachInterv.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CoachInterv.Infrastructure.Discovery;

public class StartDiscoverySessionService
    : IStartDiscoverySessionService
{
    private readonly CoachIntervDbContext _dbContext;

    public StartDiscoverySessionService(
        CoachIntervDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<StartDiscoverySessionResponse?> StartAsync(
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
        {
            return null;
        }

        if (session.Status != DiscoverySessionStatus.Created)
        {
            throw new InvalidOperationException(
                "Only discovery sessions with Created status can be started.");
        }

        var startedAtUtc = DateTime.UtcNow;

        // Atomically transition the session from Created to InProgress.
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

        var welcomeMessage = new DiscoveryMessage
        {
            DiscoverySessionId = sessionId,
            Role = DiscoveryMessageRole.Assistant,
            Content = """
                Hello! I'm CoachInterv, your AI Career Discovery Interviewer.

                I'll spend up to 10 minutes learning about your professional background, experience, technical skills, projects, career interests, and goals.

                I'll ask one question at a time and may ask follow-up questions to understand your experience better.

                You can answer naturally. There is no form to complete, and I'll avoid asking for information you've already provided.

                Let's begin!

                What is your current or most recent professional role?
                """,
            CreatedAtUtc = startedAtUtc
        };

        _dbContext.DiscoveryMessages.Add(welcomeMessage);

        await _dbContext.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return new StartDiscoverySessionResponse
        {
            Id = session.Id,
            Status = DiscoverySessionStatus.InProgress.ToString(),
            StartedAtUtc = startedAtUtc,
            CompletedAtUtc = null,
            CreatedAtUtc = session.CreatedAtUtc,
            AssistantMessage = new StartDiscoveryMessageResponse
            {
                Id = welcomeMessage.Id,
                Role = welcomeMessage.Role.ToString(),
                Content = welcomeMessage.Content,
                CreatedAtUtc = welcomeMessage.CreatedAtUtc
            }
        };
    }
}
