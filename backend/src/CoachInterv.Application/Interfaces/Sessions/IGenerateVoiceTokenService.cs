using CoachInterv.Application.Features.Sessions.GenerateVoiceToken;

namespace CoachInterv.Application.Interfaces.Sessions;

public interface IGenerateVoiceTokenService
{
    Task<GenerateVoiceTokenResponse?> GenerateAsync(
        Guid sessionId,
        Guid userId,
        CancellationToken cancellationToken = default);
}