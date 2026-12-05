using CoachInterv.Application.Features.Sessions.AddInterviewMessage;

namespace CoachInterv.Application.Interfaces.Sessions;

public interface IAddInterviewMessageService
{
    Task<AddInterviewMessageResponse?> AddAsync(
        Guid sessionId,
        Guid userId,
        AddInterviewMessageRequest request,
        CancellationToken cancellationToken = default);
}