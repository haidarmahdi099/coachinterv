using CoachInterv.Application.Features.Evaluation.GenerateInterviewEvaluation;

namespace CoachInterv.Application.Interfaces.Evaluation;

public interface IGenerateInterviewEvaluationService
{
    Task<GenerateInterviewEvaluationResponse?> GenerateAsync(
        Guid sessionId,
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<GenerateInterviewEvaluationResponse?> GetAsync(
        Guid sessionId,
        Guid userId,
        CancellationToken cancellationToken = default);
}