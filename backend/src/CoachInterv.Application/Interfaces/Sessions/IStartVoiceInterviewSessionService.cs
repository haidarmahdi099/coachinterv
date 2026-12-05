using CoachInterv.Application.Features.Sessions.StartVoiceInterviewSession;

namespace CoachInterv.Application.Interfaces.Sessions;

public interface IStartVoiceInterviewSessionService
{
    Task<StartVoiceInterviewSessionResponse?> StartAsync(
        Guid sessionId,
        Guid userId,
        CancellationToken cancellationToken = default);
}