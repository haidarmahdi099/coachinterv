using CoachInterv.Application.Features.Sessions.SendInterviewMessage;

namespace CoachInterv.Application.Interfaces.Sessions;

public interface IInterviewAgentClient
{
    Task<InterviewAgentResponse> GenerateResponseAsync(
        InterviewAgentRequest request,
        CancellationToken cancellationToken = default);
}