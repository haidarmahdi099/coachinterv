using CoachInterv.Application.Features.Voice.GetInterviewVoiceContext;

namespace CoachInterv.Application.Interfaces.Voice;

public interface IGetInterviewVoiceContextService
{
    Task<GetInterviewVoiceContextResponse?> GetAsync(
        Guid sessionId,
        CancellationToken cancellationToken = default);
}
