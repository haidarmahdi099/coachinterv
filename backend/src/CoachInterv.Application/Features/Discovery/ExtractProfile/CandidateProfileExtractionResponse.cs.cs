
using System.Text.Json.Serialization;

namespace CoachInterv.Application.Features.Discovery.ExtractProfile;

public class CandidateProfileExtractionResponse
{
    [JsonPropertyName("professional_title")]
    public string? ProfessionalTitle { get; set; }

    [JsonPropertyName("current_role")]
    public string? CurrentRole { get; set; }

    [JsonPropertyName("professional_summary")]
    public string? ProfessionalSummary { get; set; }

    [JsonPropertyName("years_of_experience")]
    public decimal? YearsOfExperience { get; set; }

    [JsonPropertyName("target_role")]
    public string? TargetRole { get; set; }

    [JsonPropertyName("career_goals")]
    public string? CareerGoals { get; set; }

    [JsonPropertyName("skills")]
    public List<string> Skills { get; set; } = [];

    [JsonPropertyName("projects")]
    public List<CandidateProjectExtractionResponse> Projects { get; set; } = [];
}

public class CandidateProjectExtractionResponse
{
    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("description")]
    public string? Description { get; set; }

    [JsonPropertyName("technologies")]
    public List<string> Technologies { get; set; } = [];
}
