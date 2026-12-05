namespace CoachInterv.Application.Features.Sessions.StartVoiceInterviewSession;

public class StartVoiceInterviewSessionResponse
{
    public Guid Id { get; set; }

    public Guid InterviewPlanId { get; set; }

    public string Status { get; set; } = string.Empty;

    public string RoomName { get; set; } = string.Empty;

    public DateTime StartedAtUtc { get; set; }

    public DateTime CreatedAtUtc { get; set; }
}