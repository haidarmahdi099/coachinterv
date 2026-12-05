using CoachInterv.Application.Features.Sessions.CompleteInterviewSession;

namespace CoachInterv.Application.Interfaces.Voice;

public interface ICompleteInterviewVoiceSessionService
{
    Task<CompleteInterviewSessionResponse?> CompleteAsync(
        Guid sessionId,
        CancellationToken cancellationToken = default);
}
