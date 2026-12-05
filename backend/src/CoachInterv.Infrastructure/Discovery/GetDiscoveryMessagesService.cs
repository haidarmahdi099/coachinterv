using CoachInterv.Application.Features.Discovery.GetMessages;
using CoachInterv.Application.Interfaces.Discovery;
using CoachInterv.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CoachInterv.Infrastructure.Discovery;

public class GetDiscoveryMessagesService : IGetDiscoveryMessagesService
{
    private readonly CoachIntervDbContext _dbContext;

    public GetDiscoveryMessagesService(CoachIntervDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<GetDiscoveryMessagesResponse?> GetAsync(
        Guid sessionId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var sessionExists = await _dbContext.DiscoverySessions
            .AnyAsync(
                x => x.Id == sessionId && x.UserId == userId,
                cancellationToken);

        if (!sessionExists)
            return null;

        var messages = await _dbContext.DiscoveryMessages
            .AsNoTracking()
            .Where(x => x.DiscoverySessionId == sessionId)
            .OrderBy(x => x.CreatedAtUtc)
            .ThenBy(x => x.Id)
            .Select(x => new DiscoveryMessageItemResponse
            {
                Id = x.Id,
                Role = x.Role.ToString(),
                Content = x.Content,
                CreatedAtUtc = x.CreatedAtUtc
            })
            .ToListAsync(cancellationToken);

        return new GetDiscoveryMessagesResponse
        {
            DiscoverySessionId = sessionId,
            Messages = messages
        };
    }
}