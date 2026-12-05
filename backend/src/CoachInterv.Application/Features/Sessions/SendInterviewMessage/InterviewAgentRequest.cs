using CoachInterv.Domain.Enums;

namespace CoachInterv.Application.Features.Sessions.SendInterviewMessage;

public class InterviewAgentRequest
{
    public InterviewPlanAgentInput InterviewPlan { get; set; } = new();

    public List<InterviewAgentMessageInput> Conversation { get; set; } = [];
}

public class InterviewPlanAgentInput
{
    public string Title { get; set; } = string.Empty;

    public string TargetRole { get; set; } = string.Empty;

    public ExperienceLevel ExperienceLevel { get; set; }

    public string? Overview { get; set; }

    public int EstimatedDurationMinutes { get; set; }

    public List<InterviewPlanTopicAgentInput> Topics { get; set; } = [];
}

public class InterviewPlanTopicAgentInput
{
    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public string? Objective { get; set; }

    public int Sequence { get; set; }

    public ProficiencyLevel? ExpectedProficiencyLevel { get; set; }
}

public class InterviewAgentMessageInput
{
    public string Role { get; set; } = string.Empty;

    public string Content { get; set; } = string.Empty;
}