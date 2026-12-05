using CoachInterv.Domain.Enums;

namespace CoachInterv.Domain.Entities;

public class InterviewSession
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid InterviewPlanId { get; set; }

    public InterviewSessionStatus Status { get; set; }
        = InterviewSessionStatus.Created;

    // LiveKit integration
    public string? RoomName { get; set; }

    // Session lifecycle
    public DateTime? StartedAtUtc { get; set; }

    public DateTime? CompletedAtUtc { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAtUtc { get; set; }

    public InterviewPlan InterviewPlan { get; set; } = null!;

    public ICollection<InterviewMessage> Messages { get; set; }
        = new List<InterviewMessage>();

    public InterviewEvaluation? Evaluation { get; set; }
}