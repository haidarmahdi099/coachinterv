using CoachInterv.Application.Features.Discovery.SendMessage;

namespace CoachInterv.Application.Interfaces.Discovery;

public interface ISendDiscoveryMessageService
{
    Task<SendDiscoveryMessageResponse?> SendAsync(
        Guid sessionId,
        Guid userId,
        string content,
        CancellationToken cancellationToken = default);
}