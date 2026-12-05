using CoachInterv.Application.Features.Sessions.GetInterviewSessionHistory;

namespace CoachInterv.Application.Interfaces.Sessions;

public interface IGetInterviewSessionHistoryService
{
    Task<GetInterviewSessionHistoryResponse> GetAsync(
        Guid userId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);
}