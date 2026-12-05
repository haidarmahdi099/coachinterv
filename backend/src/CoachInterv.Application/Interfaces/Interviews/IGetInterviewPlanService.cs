using CoachInterv.Application.Features.Interviews.GetInterviewPlan;

namespace CoachInterv.Application.Interfaces.Interviews;

public interface IGetInterviewPlanService
{
    Task<GetInterviewPlanResponse?> GetAsync(
        Guid interviewPlanId,
        Guid userId,
        CancellationToken cancellationToken = default);
}