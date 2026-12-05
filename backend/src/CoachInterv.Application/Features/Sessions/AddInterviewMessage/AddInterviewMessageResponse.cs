namespace CoachInterv.Application.Features.Sessions.AddInterviewMessage;

public class AddInterviewMessageResponse
{
    public Guid Id { get; set; }

    public Guid InterviewSessionId { get; set; }

    public string Role { get; set; } = string.Empty;

    public string Content { get; set; } = string.Empty;

    public Guid? ReplyToMessageId { get; set; }

    public DateTime CreatedAtUtc { get; set; }
}