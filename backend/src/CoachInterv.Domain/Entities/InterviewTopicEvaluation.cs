namespace CoachInterv.Domain.Entities;

public class InterviewTopicEvaluation
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid InterviewEvaluationId { get; set; }

    public Guid InterviewPlanTopicId { get; set; }

    // Topic score: 0–100
    public decimal Score { get; set; }

    public string Feedback { get; set; } = string.Empty;

    public List<string> Strengths { get; set; } = [];

    public List<string> KnowledgeGaps { get; set; } = [];

    public List<string> Recommendations { get; set; } = [];

    public InterviewEvaluation InterviewEvaluation { get; set; } = null!;

    public InterviewPlanTopic InterviewPlanTopic { get; set; } = null!;
}