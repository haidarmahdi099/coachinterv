using CoachInterv.Application.Features.Sessions.StartInterviewSession;

namespace CoachInterv.Application.Interfaces.Sessions;

public interface IStartInterviewSessionService
{
    Task<StartInterviewSessionResponse?> StartAsync(
        Guid sessionId,
        Guid userId,
        CancellationToken cancellationToken = default);
}