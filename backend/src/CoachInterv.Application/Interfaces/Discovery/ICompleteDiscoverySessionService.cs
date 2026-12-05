using CoachInterv.Application.Features.Discovery.CompleteSession;

namespace CoachInterv.Application.Interfaces.Discovery;

public interface ICompleteDiscoverySessionService
{
    Task<CompleteDiscoverySessionResponse?> CompleteAsync(
        Guid sessionId,
        Guid userId,
        CancellationToken cancellationToken = default,
        string? completionMessage = null);
}