using CoachInterv.Application.Features.Interviews.GetInterviewPlanHistory;
using CoachInterv.Application.Interfaces.Interviews;
using CoachInterv.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CoachInterv.Infrastructure.Interviews;

public class GetInterviewPlanHistoryService
    : IGetInterviewPlanHistoryService
{
    private readonly CoachIntervDbContext _dbContext;

    public GetInterviewPlanHistoryService(
        CoachIntervDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<GetInterviewPlanHistoryResponse> GetAsync(
        Guid userId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.InterviewPlans
            .AsNoTracking()
            .Where(x => x.CandidateProfile.UserId == userId);

        var totalCount = await query.CountAsync(cancellationToken);

        var totalPages = (int)Math.Ceiling(
            totalCount / (double)pageSize);

        var plans = await query
            .OrderByDescending(x => x.CreatedAtUtc)
            .ThenByDescending(x => x.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new GetInterviewPlanHistoryItemResponse
            {
                Id = x.Id,
                Title = x.Title,
                TargetRole = x.TargetRole,
                ExperienceLevel = x.ExperienceLevel,
                EstimatedDurationMinutes = x.EstimatedDurationMinutes,
                TopicCount = x.Topics.Count,
                CreatedAtUtc = x.CreatedAtUtc
            })
            .ToListAsync(cancellationToken);

        return new GetInterviewPlanHistoryResponse
        {
            Items = plans,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount,
            TotalPages = totalPages,
            HasPreviousPage = page > 1,
            HasNextPage = page < totalPages
        };
    }
}