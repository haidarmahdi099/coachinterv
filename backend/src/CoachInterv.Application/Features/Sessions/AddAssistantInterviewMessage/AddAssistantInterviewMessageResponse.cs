namespace CoachInterv.Application.Features.Sessions.AddAssistantInterviewMessage;

public class AddAssistantInterviewMessageResponse
{
    public Guid Id { get; set; }

    public Guid InterviewSessionId { get; set; }

    public string Role { get; set; } = string.Empty;

    public string Content { get; set; } = string.Empty;

    public string Action { get; set; } = string.Empty;

    public Guid? InterviewPlanTopicId { get; set; }

    public DateTime CreatedAtUtc { get; set; }
}