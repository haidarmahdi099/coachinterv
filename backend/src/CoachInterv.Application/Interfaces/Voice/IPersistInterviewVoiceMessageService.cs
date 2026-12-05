using CoachInterv.Application.Features.Voice.PersistInterviewVoiceMessage;

namespace CoachInterv.Application.Interfaces.Voice;

public interface IPersistInterviewVoiceMessageService
{
    Task<PersistInterviewVoiceMessageResponse?> PersistAsync(
        Guid sessionId,
        PersistInterviewVoiceMessageRequest request,
        CancellationToken cancellationToken = default);
}