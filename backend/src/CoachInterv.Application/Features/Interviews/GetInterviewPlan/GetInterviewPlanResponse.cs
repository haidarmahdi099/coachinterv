using CoachInterv.Domain.Enums;

namespace CoachInterv.Application.Features.Interviews.GetInterviewPlan;

public class GetInterviewPlanResponse
{
    public Guid Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string TargetRole { get; set; } = string.Empty;

    public ExperienceLevel ExperienceLevel { get; set; }

    public string? Overview { get; set; }

    public int EstimatedDurationMinutes { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public DateTime? UpdatedAtUtc { get; set; }

    public List<GetInterviewPlanTopicResponse> Topics { get; set; } = [];
}

public class GetInterviewPlanTopicResponse
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public string? Objective { get; set; }

    public int Sequence { get; set; }

    public ProficiencyLevel? ExpectedProficiencyLevel { get; set; }
}