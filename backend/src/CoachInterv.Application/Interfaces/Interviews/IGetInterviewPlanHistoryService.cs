using CoachInterv.Application.Features.Interviews.GetInterviewPlanHistory;

namespace CoachInterv.Application.Interfaces.Interviews;

public interface IGetInterviewPlanHistoryService
{
    Task<GetInterviewPlanHistoryResponse> GetAsync(
        Guid userId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);
}