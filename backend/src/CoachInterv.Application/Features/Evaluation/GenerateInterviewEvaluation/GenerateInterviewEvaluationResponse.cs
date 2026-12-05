namespace CoachInterv.Application.Features.Evaluation.GenerateInterviewEvaluation;

public class GenerateInterviewEvaluationResponse
{
    public decimal OverallScore { get; set; }

    public string OverallFeedback { get; set; } = string.Empty;

    public List<string> Strengths { get; set; } = [];

    public List<string> AreasForImprovement { get; set; } = [];

    public List<string> Recommendations { get; set; } = [];

    public List<InterviewTopicEvaluationResult> TopicEvaluations { get; set; } = [];

    public List<InterviewAnswerEvaluationResult> AnswerEvaluations { get; set; } = [];
}

public class InterviewTopicEvaluationResult
{
    public Guid InterviewPlanTopicId { get; set; }

    public decimal Score { get; set; }

    public string Feedback { get; set; } = string.Empty;

    public List<string> Strengths { get; set; } = [];

    public List<string> KnowledgeGaps { get; set; } = [];

    public List<string> Recommendations { get; set; } = [];
}

public class InterviewAnswerEvaluationResult
{
    public Guid QuestionMessageId { get; set; }

    public Guid CandidateMessageId { get; set; }

    public Guid InterviewPlanTopicId { get; set; }

    public decimal Score { get; set; }

    public string Feedback { get; set; } = string.Empty;

    public List<string> Strengths { get; set; } = [];

    public List<string> MissingConcepts { get; set; } = [];

    public List<string> Recommendations { get; set; } = [];
}