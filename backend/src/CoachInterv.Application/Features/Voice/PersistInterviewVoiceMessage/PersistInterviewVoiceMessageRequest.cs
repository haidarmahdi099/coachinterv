using CoachInterv.Domain.Enums;

namespace CoachInterv.Application.Features.Voice.PersistInterviewVoiceMessage;

public class PersistInterviewVoiceMessageRequest
{
    public string EventId { get; set; } = string.Empty;

    public InterviewMessageRole Role { get; set; }

    public string Content { get; set; } = string.Empty;

    public InterviewMessageAction? Action { get; set; }

    public Guid? InterviewPlanTopicId { get; set; }

    public Guid? ReplyToMessageId { get; set; }
}