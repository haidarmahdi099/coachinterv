using CoachInterv.Application.Features.Sessions.GetInterviewSession;

namespace CoachInterv.Application.Interfaces.Sessions;

public interface IGetInterviewSessionService
{
    Task<GetInterviewSessionResponse?> GetAsync(
        Guid sessionId,
        Guid userId,
        CancellationToken cancellationToken = default);
}