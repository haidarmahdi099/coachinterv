using CoachInterv.Domain.Enums;

namespace CoachInterv.Application.Features.Interviews.GenerateInterviewPlan;

public class InterviewPlanGenerationAgentResponse
{
    public string Title { get; set; } = string.Empty;

    public string TargetRole { get; set; } = string.Empty;

    public ExperienceLevel ExperienceLevel { get; set; }

    public string Overview { get; set; } = string.Empty;

    public int EstimatedDurationMinutes { get; set; }

    public List<InterviewPlanTopicAgentResponse> Topics { get; set; } = [];
}

public class InterviewPlanTopicAgentResponse
{
    public string Name { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string Objective { get; set; } = string.Empty;

    public int Sequence { get; set; }

    public ProficiencyLevel? ExpectedProficiencyLevel { get; set; }
}