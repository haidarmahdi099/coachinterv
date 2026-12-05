using CoachInterv.Domain.Enums;

namespace CoachInterv.Application.Features.Evaluation.GenerateInterviewEvaluation;

public class GenerateInterviewEvaluationRequest
{
    public Guid InterviewSessionId { get; set; }

    public EvaluationInterviewPlanInput InterviewPlan { get; set; } = new();

    public List<EvaluationMessageInput> Conversation { get; set; } = [];
}

public class EvaluationInterviewPlanInput
{
    public string Title { get; set; } = string.Empty;

    public string TargetRole { get; set; } = string.Empty;

    public ExperienceLevel ExperienceLevel { get; set; }

    public string? Overview { get; set; }

    public int EstimatedDurationMinutes { get; set; }

    public List<EvaluationTopicInput> Topics { get; set; } = [];
}

public class EvaluationTopicInput
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public string? Objective { get; set; }

    public int Sequence { get; set; }

    public ProficiencyLevel? ExpectedProficiencyLevel { get; set; }
}

public class EvaluationMessageInput
{
    public Guid Id { get; set; }

    public string Role { get; set; } = string.Empty;

    public string Content { get; set; } = string.Empty;

    public string? Action { get; set; }

    public Guid? InterviewPlanTopicId { get; set; }

    public Guid? ReplyToMessageId { get; set; }
}