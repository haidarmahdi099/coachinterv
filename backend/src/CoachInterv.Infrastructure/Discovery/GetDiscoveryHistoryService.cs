using CoachInterv.Application.Features.Discovery.GetHistory;
using CoachInterv.Application.Interfaces.Discovery;
using CoachInterv.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CoachInterv.Infrastructure.Discovery;

public class GetDiscoveryHistoryService : IGetDiscoveryHistoryService
{
    private readonly CoachIntervDbContext _dbContext;

    public GetDiscoveryHistoryService(CoachIntervDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<GetDiscoveryHistoryResponse> GetAsync(
        Guid userId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.DiscoverySessions
            .AsNoTracking()
            .Where(x => x.UserId == userId);

        var totalCount = await query.CountAsync(cancellationToken);

        var totalPages = (int)Math.Ceiling(
            totalCount / (double)pageSize);

        var sessions = await query
            .OrderByDescending(x => x.CreatedAtUtc)
            .ThenByDescending(x => x.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new GetDiscoveryHistoryItemResponse
            {
                Id = x.Id,
                Status = x.Status.ToString(),
                CreatedAtUtc = x.CreatedAtUtc,
                StartedAtUtc = x.StartedAtUtc,
                CompletedAtUtc = x.CompletedAtUtc
            })
            .ToListAsync(cancellationToken);

        return new GetDiscoveryHistoryResponse
        {
            Items = sessions,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount,
            TotalPages = totalPages,
            HasPreviousPage = page > 1,
            HasNextPage = page < totalPages
        };
    }
}