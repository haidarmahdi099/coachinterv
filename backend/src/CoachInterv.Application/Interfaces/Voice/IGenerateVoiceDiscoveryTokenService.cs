using CoachInterv.Application.Features.Sessions.GenerateVoiceToken;

namespace CoachInterv.Application.Interfaces.Voice;

public interface IGenerateVoiceDiscoveryTokenService
{
    Task<GenerateVoiceTokenResponse?> GenerateAsync(
        Guid sessionId,
        Guid userId,
        CancellationToken cancellationToken = default);
}