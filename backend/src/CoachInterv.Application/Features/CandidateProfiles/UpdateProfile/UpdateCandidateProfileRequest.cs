namespace CoachInterv.Application.Features.CandidateProfiles.UpdateProfile;

public class UpdateCandidateProfileRequest
{
    public string? ProfessionalTitle { get; set; }

    public string? CurrentRole { get; set; }

    public string? ProfessionalSummary { get; set; }

    public decimal YearsOfExperience { get; set; }

    public string? TargetRole { get; set; }

    public string? CareerGoals { get; set; }

    public List<string>? Skills { get; set; }

    public List<CandidateProjectUpdateRequest>? Projects { get; set; }
}

public class CandidateProjectUpdateRequest
{
    public string? Name { get; set; }

    public string? Description { get; set; }

    public List<string> Technologies { get; set; } = [];
}