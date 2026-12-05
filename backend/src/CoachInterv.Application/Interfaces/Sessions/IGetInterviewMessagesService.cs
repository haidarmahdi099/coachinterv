using CoachInterv.Application.Features.Sessions.GetInterviewMessages;

namespace CoachInterv.Application.Interfaces.Sessions;

public interface IGetInterviewMessagesService
{
    Task<GetInterviewMessagesResponse?> GetAsync(
        Guid sessionId,
        Guid userId,
        CancellationToken cancellationToken = default);
}