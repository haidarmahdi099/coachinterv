namespace CoachInterv.Application.Features.Sessions.GetInterviewSessionHistory;

public class GetInterviewSessionHistoryItemResponse
{
    public Guid Id { get; set; }

    public Guid InterviewPlanId { get; set; }

    public string InterviewPlanTitle { get; set; } = string.Empty;

    public string TargetRole { get; set; } = string.Empty;

    public string Status { get; set; } = string.Empty;

    public DateTime CreatedAtUtc { get; set; }

    public DateTime? StartedAtUtc { get; set; }

    public DateTime? CompletedAtUtc { get; set; }
}