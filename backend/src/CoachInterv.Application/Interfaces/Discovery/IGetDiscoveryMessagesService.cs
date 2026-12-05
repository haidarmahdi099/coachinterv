using CoachInterv.Application.Features.Discovery.GetMessages;

namespace CoachInterv.Application.Interfaces.Discovery;

public interface IGetDiscoveryMessagesService
{
    Task<GetDiscoveryMessagesResponse?> GetAsync(
        Guid sessionId,
        Guid userId,
        CancellationToken cancellationToken = default);
}