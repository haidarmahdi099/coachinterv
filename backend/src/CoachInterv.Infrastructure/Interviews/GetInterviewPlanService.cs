using CoachInterv.Application.Features.Interviews.GetInterviewPlan;
using CoachInterv.Application.Interfaces.Interviews;
using CoachInterv.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CoachInterv.Infrastructure.Interviews;

public class GetInterviewPlanService : IGetInterviewPlanService
{
    private readonly CoachIntervDbContext _dbContext;

    public GetInterviewPlanService(CoachIntervDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<GetInterviewPlanResponse?> GetAsync(
        Guid interviewPlanId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var plan = await _dbContext.InterviewPlans
            .AsNoTracking()
            .Include(x => x.Topics)
            .FirstOrDefaultAsync(
                x => x.Id == interviewPlanId &&
                     x.CandidateProfile.UserId == userId,
                cancellationToken);

        if (plan is null)
        {
            return null;
        }

        return new GetInterviewPlanResponse
        {
            Id = plan.Id,
            Title = plan.Title,
            TargetRole = plan.TargetRole,
            ExperienceLevel = plan.ExperienceLevel,
            Overview = plan.Overview,
            EstimatedDurationMinutes = plan.EstimatedDurationMinutes,
            CreatedAtUtc = plan.CreatedAtUtc,
            UpdatedAtUtc = plan.UpdatedAtUtc,

            Topics = plan.Topics
                .OrderBy(x => x.Sequence)
                .Select(topic => new GetInterviewPlanTopicResponse
                {
                    Id = topic.Id,
                    Name = topic.Name,
                    Description = topic.Description,
                    Objective = topic.Objective,
                    Sequence = topic.Sequence,
                    ExpectedProficiencyLevel =
                        topic.ExpectedProficiencyLevel
                })
                .ToList()
        };
    }
}