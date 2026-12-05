namespace CoachInterv.Application.Features.Sessions.CancelInterviewSession;

public class CancelInterviewSessionResponse
{
    public Guid Id { get; set; }

    public Guid InterviewPlanId { get; set; }

    public string Status { get; set; } = string.Empty;

    public DateTime? StartedAtUtc { get; set; }

    public DateTime? CompletedAtUtc { get; set; }

    public DateTime CreatedAtUtc { get; set; }
}