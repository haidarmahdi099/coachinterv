
using CoachInterv.Application.Features.Evaluation.GenerateInterviewEvaluation;
using CoachInterv.Application.Interfaces.Evaluation;
using CoachInterv.Domain.Entities;
using CoachInterv.Domain.Enums;
using CoachInterv.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CoachInterv.Infrastructure.Evaluation;

public class GenerateInterviewEvaluationService
    : IGenerateInterviewEvaluationService
{
    private readonly CoachIntervDbContext _dbContext;
    private readonly IInterviewEvaluationAgentClient _agentClient;

    public GenerateInterviewEvaluationService(
        CoachIntervDbContext dbContext,
        IInterviewEvaluationAgentClient agentClient)
    {
        _dbContext = dbContext;
        _agentClient = agentClient;
    }

    public async Task<GenerateInterviewEvaluationResponse?> GenerateAsync(
        Guid sessionId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        // Retrieve the completed session, its plan,
        // conversation, and any existing evaluation.
        var session = await _dbContext.InterviewSessions
            .AsNoTracking()
            .AsSplitQuery()
            .Include(x => x.InterviewPlan)
                .ThenInclude(x => x.Topics)
            .Include(x => x.Messages)
            .Include(x => x.Evaluation)
                .ThenInclude(x => x!.TopicEvaluations)
            .Include(x => x.Evaluation)
                .ThenInclude(x => x!.AnswerEvaluations)
            .FirstOrDefaultAsync(
                x => x.Id == sessionId &&
                     x.InterviewPlan.CandidateProfile.UserId == userId,
                cancellationToken);

        if (session is null)
        {
            return null;
        }

        if (session.Status != InterviewSessionStatus.Completed)
        {
            throw new InvalidOperationException(
                "Only completed interview sessions can be evaluated.");
        }

        // Return the existing evaluation instead of generating duplicates.
        if (session.Evaluation is not null)
        {
            return MapEvaluation(session.Evaluation);
        }

        var orderedMessages = session.Messages
            .OrderBy(x => x.CreatedAtUtc)
            .ThenBy(x => x.Id)
            .ToList();

        if (orderedMessages.Count == 0)
        {
            throw new InvalidOperationException(
                "The interview session contains no messages.");
        }

        // Build the Python Evaluation Agent request.
        var agentRequest = new GenerateInterviewEvaluationRequest
        {
            InterviewSessionId = sessionId,

            InterviewPlan = new EvaluationInterviewPlanInput
            {
                Title = session.InterviewPlan.Title,
                TargetRole = session.InterviewPlan.TargetRole,
                ExperienceLevel = session.InterviewPlan.ExperienceLevel,
                Overview = session.InterviewPlan.Overview,
                EstimatedDurationMinutes =
                    session.InterviewPlan.EstimatedDurationMinutes,

                Topics = session.InterviewPlan.Topics
                    .OrderBy(x => x.Sequence)
                    .Select(topic => new EvaluationTopicInput
                    {
                        Id = topic.Id,
                        Name = topic.Name,
                        Description = topic.Description,
                        Objective = topic.Objective,
                        Sequence = topic.Sequence,
                        ExpectedProficiencyLevel =
                            topic.ExpectedProficiencyLevel
                    })
                    .ToList()
            },

            Conversation = orderedMessages
                .Select(message => new EvaluationMessageInput
                {
                    Id = message.Id,
                    Role = message.Role.ToString(),
                    Content = message.Content,
                    Action = message.Action?.ToString(),
                    InterviewPlanTopicId =
                        message.InterviewPlanTopicId,
                    ReplyToMessageId = message.ReplyToMessageId
                })
                .ToList()
        };

        // Generate the evaluation using Gemini.
        var agentResponse = await _agentClient.GenerateAsync(
            agentRequest,
            cancellationToken);

        // Validate the complete response before persistence.
        ValidateEvaluationResponse(
            agentResponse,
            orderedMessages,
            session.InterviewPlan.Topics);

        // Create the overall evaluation.
        var evaluation = new InterviewEvaluation
        {
            InterviewSessionId = sessionId,
            OverallScore = agentResponse.OverallScore,
            OverallFeedback = agentResponse.OverallFeedback.Trim(),
            Strengths = agentResponse.Strengths.ToList(),
            AreasForImprovement =
                agentResponse.AreasForImprovement.ToList(),
            Recommendations = agentResponse.Recommendations.ToList()
        };

        // Create topic evaluations.
        foreach (var topic in agentResponse.TopicEvaluations)
        {
            evaluation.TopicEvaluations.Add(
                new InterviewTopicEvaluation
                {
                    InterviewPlanTopicId =
                        topic.InterviewPlanTopicId,
                    Score = topic.Score,
                    Feedback = topic.Feedback.Trim(),
                    Strengths = topic.Strengths.ToList(),
                    KnowledgeGaps = topic.KnowledgeGaps.ToList(),
                    Recommendations = topic.Recommendations.ToList()
                });
        }

        // Create individual answer evaluations.
        foreach (var answer in agentResponse.AnswerEvaluations)
        {
            evaluation.AnswerEvaluations.Add(
                new InterviewAnswerEvaluation
                {
                    QuestionMessageId = answer.QuestionMessageId,
                    CandidateMessageId = answer.CandidateMessageId,
                    InterviewPlanTopicId =
                        answer.InterviewPlanTopicId,
                    Score = answer.Score,
                    Feedback = answer.Feedback.Trim(),
                    Strengths = answer.Strengths.ToList(),
                    MissingConcepts = answer.MissingConcepts.ToList(),
                    Recommendations = answer.Recommendations.ToList()
                });
        }

        // Persist the complete evaluation.
        // EF Core wraps the SaveChanges operation in a transaction.
        _dbContext.InterviewEvaluations.Add(evaluation);

        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapEvaluation(evaluation);
    }

    public async Task<GenerateInterviewEvaluationResponse?> GetAsync(
    Guid sessionId,
    Guid userId,
    CancellationToken cancellationToken = default)
    {
        var session = await _dbContext.InterviewSessions
            .AsNoTracking()
            .AsSplitQuery()
            .Include(x => x.Evaluation)
                .ThenInclude(x => x!.TopicEvaluations)
            .Include(x => x.Evaluation)
                .ThenInclude(x => x!.AnswerEvaluations)
            .FirstOrDefaultAsync(
                x => x.Id == sessionId &&
                     x.InterviewPlan.CandidateProfile.UserId == userId,
                cancellationToken);

        if (session is null)
        {
            return null;
        }

        if (session.Status != InterviewSessionStatus.Completed)
        {
            throw new InvalidOperationException(
                "Evaluations can only be retrieved for completed interview sessions.");
        }

        if (session.Evaluation is null)
        {
            return null;
        }

        return MapEvaluation(session.Evaluation);
    }

    private static void ValidateEvaluationResponse(
        GenerateInterviewEvaluationResponse response,
        List<InterviewMessage> messages,
        ICollection<InterviewPlanTopic> topics)
    {
        if (response.OverallScore < 0 ||
            response.OverallScore > 100 ||
            string.IsNullOrWhiteSpace(response.OverallFeedback))
        {
            throw new InvalidOperationException(
                "The Interview Evaluation Agent returned an invalid overall evaluation.");
        }

        if (response.AnswerEvaluations is null ||
            response.TopicEvaluations is null)
        {
            throw new InvalidOperationException(
                "The Interview Evaluation Agent returned incomplete evaluations.");
        }

        var topicIds = topics
            .Select(x => x.Id)
            .ToHashSet();

        var messagesById = messages
            .ToDictionary(x => x.Id);

        // Build the valid technical question-and-answer pairs.
        var validPairs = new Dictionary<
            (Guid QuestionId, Guid CandidateId), Guid>();

        foreach (var candidateMessage in messages.Where(
                     x => x.Role == InterviewMessageRole.Candidate))
        {
            if (candidateMessage.ReplyToMessageId is null)
                continue;

            if (!messagesById.TryGetValue(
                    candidateMessage.ReplyToMessageId.Value,
                    out var questionMessage))
            {
                throw new InvalidOperationException(
                    "A candidate answer references an unknown question.");
            }

            if (questionMessage.Role != InterviewMessageRole.Assistant)
            {
                throw new InvalidOperationException(
                    "A candidate answer must reference an assistant message.");
            }

            if (questionMessage.Action == InterviewMessageAction.Redirect)
                continue;

            if (questionMessage.Action is not (
                    InterviewMessageAction.Question or
                    InterviewMessageAction.FollowUp))
            {
                throw new InvalidOperationException(
                    "A candidate answer references an invalid technical question.");
            }

            if (questionMessage.CreatedAtUtc >
                candidateMessage.CreatedAtUtc)
            {
                throw new InvalidOperationException(
                    "A candidate answer cannot precede its question.");
            }

            var topicId = questionMessage.InterviewPlanTopicId;

            if (!topicId.HasValue || !topicIds.Contains(topicId.Value))
            {
                throw new InvalidOperationException(
                    "A technical question references an invalid interview topic.");
            }

            var pair = (
                questionMessage.Id,
                candidateMessage.Id);

            if (!validPairs.TryAdd(pair, topicId.Value))
            {
                throw new InvalidOperationException(
                    "Duplicate question-and-answer relationships were found.");
            }
        }

        if (validPairs.Count == 0)
        {
            throw new InvalidOperationException(
                "There are no valid technical answers to evaluate.");
        }

        // Validate individual answer evaluations.
        var returnedPairs = new HashSet<
            (Guid QuestionId, Guid CandidateId)>();

        foreach (var answer in response.AnswerEvaluations)
        {
            var pair = (
                answer.QuestionMessageId,
                answer.CandidateMessageId);

            if (!validPairs.TryGetValue(pair, out var expectedTopicId))
            {
                throw new InvalidOperationException(
                    "The evaluation references an invalid question-and-answer pair.");
            }

            if (!returnedPairs.Add(pair))
            {
                throw new InvalidOperationException(
                    "The evaluation contains duplicate answer evaluations.");
            }

            if (answer.InterviewPlanTopicId != expectedTopicId)
            {
                throw new InvalidOperationException(
                    "The answer evaluation references an incorrect interview topic.");
            }

            if (answer.Score < 0 ||
                answer.Score > 100 ||
                string.IsNullOrWhiteSpace(answer.Feedback))
            {
                throw new InvalidOperationException(
                    "The evaluation contains an invalid answer score or feedback.");
            }
        }

        if (!returnedPairs.SetEquals(validPairs.Keys))
        {
            throw new InvalidOperationException(
                "The evaluation does not cover every valid candidate answer.");
        }

        // Validate topic evaluations.
        var assessedTopicIds = validPairs.Values.ToHashSet();

        var returnedTopicIds = new HashSet<Guid>();

        foreach (var topic in response.TopicEvaluations)
        {
            if (!topicIds.Contains(topic.InterviewPlanTopicId) ||
                !assessedTopicIds.Contains(topic.InterviewPlanTopicId))
            {
                throw new InvalidOperationException(
                    "The evaluation references an invalid or unassessed topic.");
            }

            if (!returnedTopicIds.Add(topic.InterviewPlanTopicId))
            {
                throw new InvalidOperationException(
                    "The evaluation contains duplicate topic evaluations.");
            }

            if (topic.Score < 0 ||
                topic.Score > 100 ||
                string.IsNullOrWhiteSpace(topic.Feedback))
            {
                throw new InvalidOperationException(
                    "The evaluation contains an invalid topic score or feedback.");
            }
        }

        if (!returnedTopicIds.SetEquals(assessedTopicIds))
        {
            throw new InvalidOperationException(
                "The evaluation does not cover every assessed interview topic.");
        }
        // Verify that every topic score matches its answer scores.
        foreach (var topic in response.TopicEvaluations)
        {
            var answerScores = response.AnswerEvaluations
                .Where(x =>
                    x.InterviewPlanTopicId == topic.InterviewPlanTopicId)
                .Select(x => x.Score)
                .ToList();

            if (answerScores.Count == 0)
            {
                throw new InvalidOperationException(
                    "A topic evaluation has no associated answer evaluations.");
            }

            var expectedTopicScore = decimal.Round(
                answerScores.Average(),
                2,
                MidpointRounding.ToEven);

            if (Math.Abs(topic.Score - expectedTopicScore) > 0.01m)
            {
                throw new InvalidOperationException(
                    "The topic score does not match its individual answer scores.");
            }
        }

        // Verify the overall score against the topic scores.
        var expectedOverallScore = decimal.Round(
            response.TopicEvaluations.Average(x => x.Score),
            2,
            MidpointRounding.ToEven);

        if (Math.Abs(response.OverallScore - expectedOverallScore) > 0.01m)
        {
            throw new InvalidOperationException(
                "The overall score does not match the assessed topic scores.");
        }
    }

    private static GenerateInterviewEvaluationResponse MapEvaluation(
        InterviewEvaluation evaluation)
    {
        return new GenerateInterviewEvaluationResponse
        {
            OverallScore = evaluation.OverallScore,
            OverallFeedback = evaluation.OverallFeedback,
            Strengths = evaluation.Strengths.ToList(),
            AreasForImprovement =
                evaluation.AreasForImprovement.ToList(),
            Recommendations = evaluation.Recommendations.ToList(),

            TopicEvaluations = evaluation.TopicEvaluations
                .Select(topic => new InterviewTopicEvaluationResult
                {
                    InterviewPlanTopicId = topic.InterviewPlanTopicId,
                    Score = topic.Score,
                    Feedback = topic.Feedback,
                    Strengths = topic.Strengths.ToList(),
                    KnowledgeGaps = topic.KnowledgeGaps.ToList(),
                    Recommendations = topic.Recommendations.ToList()
                })
                .ToList(),

            AnswerEvaluations = evaluation.AnswerEvaluations
                .Select(answer => new InterviewAnswerEvaluationResult
                {
                    QuestionMessageId = answer.QuestionMessageId,
                    CandidateMessageId = answer.CandidateMessageId,
                    InterviewPlanTopicId = answer.InterviewPlanTopicId,
                    Score = answer.Score,
                    Feedback = answer.Feedback,
                    Strengths = answer.Strengths.ToList(),
                    MissingConcepts = answer.MissingConcepts.ToList(),
                    Recommendations = answer.Recommendations.ToList()
                })
                .ToList()
        };
    }
}
