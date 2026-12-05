using CoachInterv.Application.Features.Evaluation.GenerateInterviewEvaluation;

namespace CoachInterv.Application.Interfaces.Evaluation;

public interface IInterviewEvaluationAgentClient
{
    Task<GenerateInterviewEvaluationResponse> GenerateAsync(
        GenerateInterviewEvaluationRequest request,
        CancellationToken cancellationToken = default);
}