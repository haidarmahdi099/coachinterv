using CoachInterv.Application.Features.Voice.UpdateDiscoveryVoiceProgress;

namespace CoachInterv.Application.Interfaces.Voice;

public interface IUpdateDiscoveryVoiceProgressService
{
    Task<UpdateDiscoveryVoiceProgressResponse?> UpdateAsync(
        Guid sessionId,
        UpdateDiscoveryVoiceProgressRequest request,
        CancellationToken cancellationToken = default);
}