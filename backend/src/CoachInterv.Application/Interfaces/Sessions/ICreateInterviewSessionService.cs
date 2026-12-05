using CoachInterv.Application.Features.Sessions.CreateInterviewSession;

namespace CoachInterv.Application.Interfaces.Sessions;

public interface ICreateInterviewSessionService
{
    Task<CreateInterviewSessionResponse?> CreateAsync(
        Guid interviewPlanId,
        Guid userId,
        CancellationToken cancellationToken = default);
}