using CoachInterv.Application.Features.Interviews.GenerateInterviewPlan;

namespace CoachInterv.Application.Interfaces.Interviews;

public interface IGenerateInterviewPlanService
{
    Task<GenerateInterviewPlanResponse?> GenerateAsync(
        Guid userId,
        CancellationToken cancellationToken = default);
}