using CoachInterv.Application.Features.Discovery.CancelSession;

namespace CoachInterv.Application.Interfaces.Discovery;

public interface ICancelDiscoverySessionService
{
    Task<CancelDiscoverySessionResponse?> CancelAsync(
        Guid sessionId,
        Guid userId,
        CancellationToken cancellationToken = default);
}