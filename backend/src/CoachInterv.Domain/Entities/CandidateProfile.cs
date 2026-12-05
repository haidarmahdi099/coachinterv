
namespace CoachInterv.Domain.Entities;

public class CandidateProfile
{
    public Guid Id { get; set; } = Guid.NewGuid();

    // Owner of this candidate profile
    public Guid UserId { get; set; }

    // Professional background
    public string? ProfessionalTitle { get; set; }

    public string? CurrentRole { get; set; }

    public string? ProfessionalSummary { get; set; }

    public decimal? YearsOfExperience { get; set; }

    // Career objectives
    public string? TargetRole { get; set; }

    public string? CareerGoals { get; set; }

    // Profile lifecycle
    public bool IsConfirmed { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAtUtc { get; set; }

    public ICollection<CandidateSkill> Skills { get; set; }
    = new List<CandidateSkill>();

    public ICollection<CandidateProject> Projects { get; set; }
        = new List<CandidateProject>();

    public ICollection<InterviewPlan> InterviewPlans { get; set; }
    = new List<InterviewPlan>();
}
