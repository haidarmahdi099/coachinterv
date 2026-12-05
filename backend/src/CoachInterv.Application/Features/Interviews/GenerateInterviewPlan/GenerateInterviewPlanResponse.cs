using CoachInterv.Domain.Enums;

namespace CoachInterv.Application.Features.Interviews.GenerateInterviewPlan;

public class GenerateInterviewPlanResponse
{
    public Guid Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string TargetRole { get; set; } = string.Empty;

    public ExperienceLevel ExperienceLevel { get; set; }

    public string Overview { get; set; } = string.Empty;

    public int EstimatedDurationMinutes { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public List<GeneratedInterviewPlanTopicResponse> Topics { get; set; } = [];
}

public class GeneratedInterviewPlanTopicResponse
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string Objective { get; set; } = string.Empty;

    public int Sequence { get; set; }

    public ProficiencyLevel? ExpectedProficiencyLevel { get; set; }
}