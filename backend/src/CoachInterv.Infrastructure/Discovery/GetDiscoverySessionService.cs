using CoachInterv.Application.Features.Discovery.GetSession;
using CoachInterv.Application.Interfaces.Discovery;
using CoachInterv.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CoachInterv.Infrastructure.Discovery;

public class GetDiscoverySessionService
    : IGetDiscoverySessionService
{
    private readonly CoachIntervDbContext _dbContext;

    public GetDiscoverySessionService(
        CoachIntervDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<GetDiscoverySessionResponse?> GetAsync(
        Guid sessionId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var session = await _dbContext.DiscoverySessions
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.Id == sessionId && x.UserId == userId,
                cancellationToken);

        if (session is null)
        {
            return null;
        }

        return new GetDiscoverySessionResponse
        {
            Id = session.Id,
            Status = session.Status.ToString(),
            StartedAtUtc = session.StartedAtUtc,
            CompletedAtUtc = session.CompletedAtUtc,
            CreatedAtUtc = session.CreatedAtUtc,
            UpdatedAtUtc = session.UpdatedAtUtc
        };
    }
}