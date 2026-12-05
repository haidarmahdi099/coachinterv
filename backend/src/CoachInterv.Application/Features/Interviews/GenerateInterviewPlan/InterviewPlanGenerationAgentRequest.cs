namespace CoachInterv.Application.Features.Interviews.GenerateInterviewPlan;

public class InterviewPlanGenerationAgentRequest
{
    public CandidateProfileAgentInput CandidateProfile { get; set; }
        = new();
}

public class CandidateProfileAgentInput
{
    public string? ProfessionalTitle { get; set; }

    public string? CurrentRole { get; set; }

    public string? ProfessionalSummary { get; set; }

    public decimal? YearsOfExperience { get; set; }

    public string? TargetRole { get; set; }

    public string? CareerGoals { get; set; }

    public List<string> Skills { get; set; } = [];

    public List<CandidateProjectAgentInput> Projects { get; set; } = [];
}

public class CandidateProjectAgentInput
{
    public string? Name { get; set; }

    public string? Description { get; set; }

    public List<string> Technologies { get; set; } = [];
}