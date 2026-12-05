using CoachInterv.Domain.Enums;

namespace CoachInterv.Application.Features.Sessions.AddAssistantInterviewMessage;

public class AddAssistantInterviewMessageRequest
{
    public string Content { get; set; } = string.Empty;

    public InterviewMessageAction Action { get; set; }

    public Guid? InterviewPlanTopicId { get; set; }
}