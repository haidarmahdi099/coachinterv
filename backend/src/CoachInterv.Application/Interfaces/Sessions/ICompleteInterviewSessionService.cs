using CoachInterv.Application.Features.Sessions.CompleteInterviewSession;

namespace CoachInterv.Application.Interfaces.Sessions;

public interface ICompleteInterviewSessionService
{
    Task<CompleteInterviewSessionResponse?> CompleteAsync(
        Guid sessionId,
        Guid userId,
        CancellationToken cancellationToken = default);
}