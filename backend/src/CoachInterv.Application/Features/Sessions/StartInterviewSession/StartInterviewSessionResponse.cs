namespace CoachInterv.Application.Features.Sessions.StartInterviewSession;

public class StartInterviewSessionResponse
{
    public Guid Id { get; set; }

    public Guid InterviewPlanId { get; set; }

    public string Status { get; set; } = string.Empty;

    public DateTime StartedAtUtc { get; set; }

    public DateTime? CompletedAtUtc { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public string AssistantMessage { get; set; } = string.Empty;

    public string Action { get; set; } = string.Empty;

    public int? TopicSequence { get; set; }
}