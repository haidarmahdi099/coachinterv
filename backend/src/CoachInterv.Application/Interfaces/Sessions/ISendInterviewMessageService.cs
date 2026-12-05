using CoachInterv.Application.Features.Sessions.SendInterviewMessage;

namespace CoachInterv.Application.Interfaces.Sessions;

public interface ISendInterviewMessageService
{
    Task<SendInterviewMessageResponse?> SendAsync(
        Guid sessionId,
        Guid userId,
        string content,
        CancellationToken cancellationToken = default);
}