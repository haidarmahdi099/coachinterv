using CoachInterv.Domain.Enums;

namespace CoachInterv.Domain.Entities;

public class InterviewPlanTopic
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid InterviewPlanId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public string? Objective { get; set; }

    public int Sequence { get; set; }

    public ProficiencyLevel? ExpectedProficiencyLevel { get; set; }

    public InterviewPlan InterviewPlan { get; set; } = null!;
}