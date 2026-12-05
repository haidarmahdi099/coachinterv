using CoachInterv.Application.Features.Discovery.CreateSession;
using CoachInterv.Application.Interfaces.Discovery;
using CoachInterv.Domain.Entities;
using CoachInterv.Domain.Enums;
using CoachInterv.Infrastructure.Persistence;

namespace CoachInterv.Infrastructure.Discovery;

public class CreateDiscoverySessionService
    : ICreateDiscoverySessionService
{
    private readonly CoachIntervDbContext _dbContext;

    public CreateDiscoverySessionService(
        CoachIntervDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<CreateDiscoverySessionResponse> CreateAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var session = new DiscoverySession
        {
            UserId = userId,
            Status = DiscoverySessionStatus.Created,
            CreatedAtUtc = DateTime.UtcNow,

            CompletedFields = [],
            MissingFields =
    [
        "professional_title",
        "current_role",
        "years_of_experience",
        "professional_summary",
        "target_role",
        "career_goals",
        "skills",
        "projects"
    ],
            NotApplicableFields = []
        };

        _dbContext.DiscoverySessions.Add(session);

        await _dbContext.SaveChangesAsync(cancellationToken);

        return new CreateDiscoverySessionResponse
        {
            Id = session.Id,
            Status = session.Status.ToString(),
            StartedAtUtc = session.StartedAtUtc,
            CompletedAtUtc = session.CompletedAtUtc,
            CreatedAtUtc = session.CreatedAtUtc
        };
    }
}