namespace CoachInterv.Application.Features.Sessions.GetInterviewSession;

public class GetInterviewSessionResponse
{
    public Guid Id { get; set; }

    public Guid InterviewPlanId { get; set; }

    public string Status { get; set; } = string.Empty;

    public string? RoomName { get; set; }

    public DateTime? StartedAtUtc { get; set; }

    public DateTime? CompletedAtUtc { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public DateTime? UpdatedAtUtc { get; set; }
}