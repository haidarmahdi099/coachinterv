using CoachInterv.Application.Features.Sessions.AddAssistantInterviewMessage;

namespace CoachInterv.Application.Interfaces.Sessions;

public interface IAddAssistantInterviewMessageService
{
    Task<AddAssistantInterviewMessageResponse?> AddAsync(
        Guid sessionId,
        AddAssistantInterviewMessageRequest request,
        CancellationToken cancellationToken = default);
}