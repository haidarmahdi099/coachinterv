using CoachInterv.Application.Features.Interviews.GenerateInterviewPlan;

namespace CoachInterv.Application.Interfaces.Interviews;

public interface IInterviewPlanAgentClient
{
    Task<InterviewPlanGenerationAgentResponse> GenerateAsync(
        InterviewPlanGenerationAgentRequest request,
        CancellationToken cancellationToken = default);
}