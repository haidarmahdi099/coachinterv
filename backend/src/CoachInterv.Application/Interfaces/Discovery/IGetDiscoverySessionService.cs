using CoachInterv.Application.Features.Discovery.GetSession;

namespace CoachInterv.Application.Interfaces.Discovery;

public interface IGetDiscoverySessionService
{
    Task<GetDiscoverySessionResponse?> GetAsync(
        Guid sessionId,
        Guid userId,
        CancellationToken cancellationToken = default);
}