using CoachInterv.Domain.Enums;

namespace CoachInterv.Domain.Entities;

public class InterviewPlan
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid CandidateProfileId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string TargetRole { get; set; } = string.Empty;

    public ExperienceLevel ExperienceLevel { get; set; }

    public string? Overview { get; set; }

    public int EstimatedDurationMinutes { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAtUtc { get; set; }

    public CandidateProfile CandidateProfile { get; set; } = null!;

    public ICollection<InterviewPlanTopic> Topics { get; set; }
        = new List<InterviewPlanTopic>();

    public ICollection<InterviewSession> Sessions { get; set; }
    = new List<InterviewSession>();
}