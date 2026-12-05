using CoachInterv.Application.Features.Discovery.CreateSession;

namespace CoachInterv.Application.Interfaces.Discovery;

public interface ICreateDiscoverySessionService
{
    Task<CreateDiscoverySessionResponse> CreateAsync(
        Guid userId,
        CancellationToken cancellationToken = default);
}