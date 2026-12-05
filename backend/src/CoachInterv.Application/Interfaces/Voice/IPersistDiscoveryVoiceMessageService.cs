using CoachInterv.Application.Features.Voice.PersistDiscoveryVoiceMessage;

namespace CoachInterv.Application.Interfaces.Voice;

public interface IPersistDiscoveryVoiceMessageService
{
    Task<PersistDiscoveryVoiceMessageResponse?> PersistAsync(
        Guid sessionId,
        PersistDiscoveryVoiceMessageRequest request,
        CancellationToken cancellationToken = default);
}