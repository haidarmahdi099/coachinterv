namespace CoachInterv.Application.Features.Voice.GetInterviewVoiceContext;

public class GetInterviewVoiceContextResponse
{
    public Guid SessionId { get; set; }
    public string Status { get; set; } = string.Empty;
    public string TargetRole { get; set; } = string.Empty;
    public string? ProfessionalTitle { get; set; }
    public string? CurrentRole { get; set; }
    public string? ProfessionalSummary { get; set; }
    public decimal? YearsOfExperience { get; set; }
    public List<string> Skills { get; set; } = [];
    public List<string> Projects { get; set; } = [];
    public List<InterviewVoiceTopic> Topics { get; set; } = [];
}

public class InterviewVoiceTopic
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Objective { get; set; }
    public int Sequence { get; set; }
}
