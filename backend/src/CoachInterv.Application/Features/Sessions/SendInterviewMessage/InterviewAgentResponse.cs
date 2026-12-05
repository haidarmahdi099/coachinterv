namespace CoachInterv.Application.Features.Sessions.SendInterviewMessage;

public class InterviewAgentResponse
{
    public string Action { get; set; } = string.Empty;

    public string Message { get; set; } = string.Empty;

    public int? TopicSequence { get; set; }
}