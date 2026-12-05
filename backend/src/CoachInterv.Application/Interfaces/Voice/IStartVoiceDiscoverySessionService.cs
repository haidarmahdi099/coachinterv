using CoachInterv.Application.Features.Voice.StartVoiceDiscoverySession;

namespace CoachInterv.Application.Interfaces.Voice;

public interface IStartVoiceDiscoverySessionService
{
    Task<StartVoiceDiscoverySessionResponse?> StartAsync(
        Guid sessionId,
        Guid userId,
        CancellationToken cancellationToken = default);
}