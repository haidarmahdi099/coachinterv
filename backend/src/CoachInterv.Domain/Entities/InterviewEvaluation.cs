namespace CoachInterv.Domain.Entities;

public class InterviewEvaluation
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid InterviewSessionId { get; set; }

    // Overall score: 0–100
    public decimal OverallScore { get; set; }

    public string OverallFeedback { get; set; } = string.Empty;

    public List<string> Strengths { get; set; } = [];

    public List<string> AreasForImprovement { get; set; } = [];

    public List<string> Recommendations { get; set; } = [];

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public InterviewSession InterviewSession { get; set; } = null!;

    public ICollection<InterviewTopicEvaluation> TopicEvaluations
    { get; set; } = new List<InterviewTopicEvaluation>();

    public ICollection<InterviewAnswerEvaluation> AnswerEvaluations
    { get; set; } = new List<InterviewAnswerEvaluation>();
}