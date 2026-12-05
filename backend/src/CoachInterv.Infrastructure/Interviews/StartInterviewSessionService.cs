using CoachInterv.Application.Features.Sessions.SendInterviewMessage;
using CoachInterv.Application.Features.Sessions.StartInterviewSession;
using CoachInterv.Application.Interfaces.Sessions;
using CoachInterv.Domain.Entities;
using CoachInterv.Domain.Enums;
using CoachInterv.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CoachInterv.Infrastructure.Interviews;

public class StartInterviewSessionService
    : IStartInterviewSessionService
{
    private readonly CoachIntervDbContext _dbContext;
    private readonly IInterviewAgentClient _agentClient;

    public StartInterviewSessionService(
        CoachIntervDbContext dbContext,
        IInterviewAgentClient agentClient)
    {
        _dbContext = dbContext;
        _agentClient = agentClient;
    }

    public async Task<StartInterviewSessionResponse?> StartAsync(
        Guid sessionId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var session = await _dbContext.InterviewSessions
            .AsNoTracking()
            .Include(x => x.InterviewPlan)
                .ThenInclude(x => x.Topics)
            .FirstOrDefaultAsync(
                x => x.Id == sessionId &&
                     x.InterviewPlan.CandidateProfile.UserId == userId,
                cancellationToken);

        if (session is null)
        {
            return null;
        }

        if (session.Status != InterviewSessionStatus.Created)
        {
            throw new InvalidOperationException(
                "Only interview sessions with Created status can be started.");
        }

        if (session.InterviewPlan.EstimatedDurationMinutes != 10)
        {
            throw new InvalidOperationException(
                "Interview sessions must have a duration of exactly 10 minutes.");
        }

        var agentRequest = new InterviewAgentRequest
        {
            InterviewPlan = new InterviewPlanAgentInput
            {
                Title = session.InterviewPlan.Title,
                TargetRole = session.InterviewPlan.TargetRole,
                ExperienceLevel = session.InterviewPlan.ExperienceLevel,
                Overview = session.InterviewPlan.Overview,
                EstimatedDurationMinutes =
                    session.InterviewPlan.EstimatedDurationMinutes,

                Topics = session.InterviewPlan.Topics
                    .OrderBy(x => x.Sequence)
                    .Select(topic => new InterviewPlanTopicAgentInput
                    {
                        Name = topic.Name,
                        Description = topic.Description,
                        Objective = topic.Objective,
                        Sequence = topic.Sequence,
                        ExpectedProficiencyLevel =
                            topic.ExpectedProficiencyLevel
                    })
                    .ToList()
            },

            Conversation = []
        };

        // Generate the opening question before changing session state.
        var agentResponse = await _agentClient.GenerateResponseAsync(
            agentRequest,
            cancellationToken);

        if (string.IsNullOrWhiteSpace(agentResponse.Message) ||
            agentResponse.Message.Length > 2000)
        {
            throw new InvalidOperationException(
                "The Interview Agent returned an invalid opening message.");
        }

        if (agentResponse.Action != "question")
        {
            throw new InvalidOperationException(
                "The Interview Agent must generate an opening interview question.");
        }

        var topicExists = session.InterviewPlan.Topics.Any(
            x => x.Sequence == agentResponse.TopicSequence);

        if (!agentResponse.TopicSequence.HasValue || !topicExists)
        {
            throw new InvalidOperationException(
                "The Interview Agent returned an invalid interview topic.");
        }

        var startedAtUtc = DateTime.UtcNow;

        // Update the session and save the opening message atomically.
        await using var transaction =
            await _dbContext.Database.BeginTransactionAsync(
                cancellationToken);

        var updatedRows = await _dbContext.InterviewSessions
            .Where(x =>
                x.Id == sessionId &&
                x.Status == InterviewSessionStatus.Created)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(
                        x => x.Status,
                        InterviewSessionStatus.InProgress)
                    .SetProperty(
                        x => x.StartedAtUtc,
                        startedAtUtc)
                    .SetProperty(
                        x => x.UpdatedAtUtc,
                        startedAtUtc),
                cancellationToken);

        if (updatedRows != 1)
        {
            throw new InvalidOperationException(
                "The interview session has already been started or its status has changed.");
        }

        var openingTopic = session.InterviewPlan.Topics
    .FirstOrDefault(
        x => x.Sequence == agentResponse.TopicSequence);

        if (openingTopic is null)
        {
            throw new InvalidOperationException(
                "The Interview Agent referenced an invalid opening topic.");
        }

        var openingMessage = new InterviewMessage
        {
            InterviewSessionId = sessionId,
            Role = InterviewMessageRole.Assistant,
            Action = InterviewMessageAction.Question,
            InterviewPlanTopicId = openingTopic.Id,
            Content = agentResponse.Message.Trim(),
            CreatedAtUtc = startedAtUtc
        };

        _dbContext.InterviewMessages.Add(openingMessage);

        await _dbContext.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return new StartInterviewSessionResponse
        {
            Id = sessionId,
            InterviewPlanId = session.InterviewPlanId,
            Status = InterviewSessionStatus.InProgress.ToString(),
            StartedAtUtc = startedAtUtc,
            CompletedAtUtc = null,
            CreatedAtUtc = session.CreatedAtUtc,
            AssistantMessage = openingMessage.Content,
            Action = agentResponse.Action,
            TopicSequence = agentResponse.TopicSequence
        };
    }
}
