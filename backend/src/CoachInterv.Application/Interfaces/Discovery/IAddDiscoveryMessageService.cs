using CoachInterv.Application.Features.Discovery.AddMessage;

namespace CoachInterv.Application.Interfaces.Discovery;

public interface IAddDiscoveryMessageService
{
    Task<AddDiscoveryMessageResponse?> AddAsync(
        Guid sessionId,
        Guid userId,
        AddDiscoveryMessageRequest request,
        CancellationToken cancellationToken = default);
}