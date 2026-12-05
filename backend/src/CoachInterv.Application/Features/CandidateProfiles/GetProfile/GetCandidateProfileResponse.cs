namespace CoachInterv.Application.Features.CandidateProfiles.GetProfile;

public class GetCandidateProfileResponse
{
    public Guid Id { get; set; }

    public string? ProfessionalTitle { get; set; }

    public string? CurrentRole { get; set; }

    public string? ProfessionalSummary { get; set; }

    public decimal? YearsOfExperience { get; set; }

    public string? TargetRole { get; set; }

    public string? CareerGoals { get; set; }

    public bool IsConfirmed { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public DateTime? UpdatedAtUtc { get; set; }

    public List<CandidateSkillResponse> Skills { get; set; } = [];

    public List<CandidateProjectResponse> Projects { get; set; } = [];
}

public class CandidateSkillResponse
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;
}

public class CandidateProjectResponse
{
    public Guid Id { get; set; }

    public string? Name { get; set; }

    public string? Description { get; set; }

    public List<string> Technologies { get; set; } = [];
}