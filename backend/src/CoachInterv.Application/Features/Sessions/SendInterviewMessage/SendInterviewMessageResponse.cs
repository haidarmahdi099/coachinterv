namespace CoachInterv.Application.Features.Sessions.SendInterviewMessage;

public class SendInterviewMessageResponse
{
    public Guid InterviewSessionId { get; set; }

    public Guid CandidateMessageId { get; set; }

    public string AssistantMessage { get; set; } = string.Empty;

    public string Action { get; set; } = string.Empty;

    public int? TopicSequence { get; set; }

    public DateTime CreatedAtUtc { get; set; }
}