using CoachInterv.Application.Features.Sessions.GetInterviewSessionHistory;
using CoachInterv.Application.Interfaces.Sessions;
using CoachInterv.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CoachInterv.Infrastructure.Interviews;

public class GetInterviewSessionHistoryService
    : IGetInterviewSessionHistoryService
{
    private readonly CoachIntervDbContext _dbContext;

    public GetInterviewSessionHistoryService(
        CoachIntervDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<GetInterviewSessionHistoryResponse> GetAsync(
        Guid userId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.InterviewSessions
            .AsNoTracking()
            .Where(x => x.InterviewPlan.CandidateProfile.UserId == userId);

        var totalCount = await query.CountAsync(cancellationToken);

        var totalPages = (int)Math.Ceiling(
            totalCount / (double)pageSize);

        var sessions = await query
            .OrderByDescending(x => x.CreatedAtUtc)
            .ThenByDescending(x => x.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new GetInterviewSessionHistoryItemResponse
            {
                Id = x.Id,
                InterviewPlanId = x.InterviewPlanId,
                InterviewPlanTitle = x.InterviewPlan.Title,
                TargetRole = x.InterviewPlan.TargetRole,
                Status = x.Status.ToString(),
                CreatedAtUtc = x.CreatedAtUtc,
                StartedAtUtc = x.StartedAtUtc,
                CompletedAtUtc = x.CompletedAtUtc
            })
            .ToListAsync(cancellationToken);

        return new GetInterviewSessionHistoryResponse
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