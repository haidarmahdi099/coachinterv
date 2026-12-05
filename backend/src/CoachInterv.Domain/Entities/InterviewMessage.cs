using CoachInterv.Domain.Enums;

namespace CoachInterv.Domain.Entities;

public class InterviewMessage
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid InterviewSessionId { get; set; }

    public InterviewMessageRole Role { get; set; }

    // AI response classification
    public InterviewMessageAction? Action { get; set; }

    // Topic associated with an AI technical question
    public Guid? InterviewPlanTopicId { get; set; }

    public InterviewPlanTopic? InterviewPlanTopic { get; set; }

    // Candidate answer references the question it answers
    public Guid? ReplyToMessageId { get; set; }

    public InterviewMessage? ReplyToMessage { get; set; }

    public ICollection<InterviewMessage> Replies { get; set; }
        = new List<InterviewMessage>();

    public string Content { get; set; } = string.Empty;

    public string? VoiceEventId { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public InterviewSession InterviewSession { get; set; } = null!;
}