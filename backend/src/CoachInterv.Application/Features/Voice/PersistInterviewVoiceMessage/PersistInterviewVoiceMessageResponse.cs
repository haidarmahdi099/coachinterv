namespace CoachInterv.Application.Features.Voice.PersistInterviewVoiceMessage;

public class PersistInterviewVoiceMessageResponse
{
    public Guid Id { get; set; }

    public Guid InterviewSessionId { get; set; }

    public string Role { get; set; } = string.Empty;

    public string Content { get; set; } = string.Empty;

    public string? Action { get; set; }

    public Guid? InterviewPlanTopicId { get; set; }

    public Guid? ReplyToMessageId { get; set; }

    public string EventId { get; set; } = string.Empty;

    public DateTime CreatedAtUtc { get; set; }

    public bool AlreadyPersisted { get; set; }
}