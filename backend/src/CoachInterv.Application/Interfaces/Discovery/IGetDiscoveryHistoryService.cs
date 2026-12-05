using CoachInterv.Application.Features.Discovery.GetHistory;

namespace CoachInterv.Application.Interfaces.Discovery;

public interface IGetDiscoveryHistoryService
{
    Task<GetDiscoveryHistoryResponse> GetAsync(
        Guid userId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);
}