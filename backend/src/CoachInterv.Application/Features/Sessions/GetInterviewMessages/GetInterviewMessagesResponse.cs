namespace CoachInterv.Application.Features.Sessions.GetInterviewMessages;

public class GetInterviewMessagesResponse
{
    public Guid InterviewSessionId { get; set; }

    public List<InterviewMessageItemResponse> Messages { get; set; } = [];
}

public class InterviewMessageItemResponse
{
    public Guid Id { get; set; }

    public string Role { get; set; } = string.Empty;

    public string Content { get; set; } = string.Empty;

    public string? Action { get; set; }

    public Guid? InterviewPlanTopicId { get; set; }

    public Guid? ReplyToMessageId { get; set; }

    public DateTime CreatedAtUtc { get; set; }
}