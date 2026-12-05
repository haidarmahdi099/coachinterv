using CoachInterv.Application.Features.Discovery.StartSession;

namespace CoachInterv.Application.Interfaces.Discovery;

public interface IStartDiscoverySessionService
{
    Task<StartDiscoverySessionResponse?> StartAsync(
        Guid sessionId,
        Guid userId,
        CancellationToken cancellationToken = default);
}