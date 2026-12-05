namespace CoachInterv.Domain.Entities;

public class InterviewAnswerEvaluation
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid InterviewEvaluationId { get; set; }

    // Original AI question
    public Guid QuestionMessageId { get; set; }

    // Candidate's corresponding answer
    public Guid CandidateMessageId { get; set; }

    public Guid InterviewPlanTopicId { get; set; }

    // Answer score: 0–100
    public decimal Score { get; set; }

    public string Feedback { get; set; } = string.Empty;

    public List<string> Strengths { get; set; } = [];

    public List<string> MissingConcepts { get; set; } = [];

    public List<string> Recommendations { get; set; } = [];

    public InterviewEvaluation InterviewEvaluation { get; set; } = null!;

    public InterviewMessage QuestionMessage { get; set; } = null!;

    public InterviewMessage CandidateMessage { get; set; } = null!;

    public InterviewPlanTopic InterviewPlanTopic { get; set; } = null!;
}