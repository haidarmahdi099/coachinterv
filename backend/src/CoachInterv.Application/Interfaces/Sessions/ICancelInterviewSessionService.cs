using CoachInterv.Application.Features.Sessions.CancelInterviewSession;

namespace CoachInterv.Application.Interfaces.Sessions;

public interface ICancelInterviewSessionService
{
    Task<CancelInterviewSessionResponse?> CancelAsync(
        Guid sessionId,
        Guid userId,
        CancellationToken cancellationToken = default);
}