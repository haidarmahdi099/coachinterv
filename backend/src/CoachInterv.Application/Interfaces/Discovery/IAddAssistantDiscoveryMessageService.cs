using CoachInterv.Application.Features.Discovery.AddAssistantMessage;

namespace CoachInterv.Application.Interfaces.Discovery;

public interface IAddAssistantDiscoveryMessageService
{
    Task<AddAssistantDiscoveryMessageResponse?> AddAsync(
        Guid sessionId,
        AddAssistantDiscoveryMessageRequest request,
        CancellationToken cancellationToken = default);
}