
using CoachInterv.Application.Features.Sessions.AddAssistantInterviewMessage;
using CoachInterv.Application.Features.Sessions.AddInterviewMessage;
using CoachInterv.Application.Features.Sessions.SendInterviewMessage;
using CoachInterv.Application.Interfaces.Sessions;
using CoachInterv.Domain.Enums;
using CoachInterv.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CoachInterv.Infrastructure.Interviews;

public class SendInterviewMessageService : ISendInterviewMessageService
{
    private const string RedirectMessage =
        "I'm CoachInterv's AI technical interviewer. " +
        "I can only discuss topics related to your technical interview. " +
        "Let's return to our technical discussion.";

    private readonly CoachIntervDbContext _dbContext;
    private readonly IAddInterviewMessageService _addMessageService;
    private readonly IGetInterviewMessagesService _getMessagesService;
    private readonly IInterviewAgentClient _agentClient;
    private readonly IAddAssistantInterviewMessageService _addAssistantMessageService;

    public SendInterviewMessageService(
        CoachIntervDbContext dbContext,
        IAddInterviewMessageService addMessageService,
        IGetInterviewMessagesService getMessagesService,
        IInterviewAgentClient agentClient,
        IAddAssistantInterviewMessageService addAssistantMessageService)
    {
        _dbContext = dbContext;
        _addMessageService = addMessageService;
        _getMessagesService = getMessagesService;
        _agentClient = agentClient;
        _addAssistantMessageService = addAssistantMessageService;
    }

    public async Task<SendInterviewMessageResponse?> SendAsync(
        Guid sessionId,
        Guid userId,
        string content,
        CancellationToken cancellationToken = default)
    {
        var errors = AddInterviewMessageRequestValidator.Validate(
            new AddInterviewMessageRequest
            {
                Content = content
            });

        if (errors.Count > 0)
        {
            throw new ArgumentException(string.Join("; ", errors));
        }

        // Retrieve the interview plan and verify ownership.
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

        // Save the candidate's answer.
        var candidateMessage = await _addMessageService.AddAsync(
            sessionId,
            userId,
            new AddInterviewMessageRequest
            {
                Content = content
            },
            cancellationToken);

        if (candidateMessage is null)
        {
            return null;
        }

        // Retrieve the complete conversation.
        var conversation = await _getMessagesService.GetAsync(
            sessionId,
            userId,
            cancellationToken);

        if (conversation is null)
        {
            return null;
        }

        // Construct the Interview Agent request.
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

            Conversation = conversation.Messages
                .Select(message => new InterviewAgentMessageInput
                {
                    Role = message.Role,
                    Content = message.Content
                })
                .ToList()
        };

        // Request the next AI interviewer response.
        var agentResponse = await _agentClient.GenerateResponseAsync(
            agentRequest,
            cancellationToken);

        if (string.IsNullOrWhiteSpace(agentResponse.Message) ||
            agentResponse.Message.Length > 2000)
        {
            throw new InvalidOperationException(
                "The Interview Agent returned an invalid message.");
        }

        // Map the AI action to the domain enum.
        var action = agentResponse.Action switch
        {
            "question" => InterviewMessageAction.Question,
            "follow_up" => InterviewMessageAction.FollowUp,
            "redirect" => InterviewMessageAction.Redirect,
            _ => throw new InvalidOperationException(
                "The Interview Agent returned an invalid action.")
        };

        Guid? topicId = null;

        if (action == InterviewMessageAction.Redirect)
        {
            // Never trust Gemini to generate its own refusal message.
            agentResponse.Message = RedirectMessage;
            agentResponse.TopicSequence = null;
        }
        else
        {
            var topic = session.InterviewPlan.Topics.FirstOrDefault(
                x => x.Sequence == agentResponse.TopicSequence);

            if (topic is null)
            {
                throw new InvalidOperationException(
                    "The Interview Agent referenced an invalid interview topic.");
            }

            topicId = topic.Id;
        }

        // Link the candidate answer to the latest unanswered
        // technical question, but never link redirected requests.
        if (action != InterviewMessageAction.Redirect)
        {
            var previousQuestion = await _dbContext.InterviewMessages
                .Where(x =>
                    x.InterviewSessionId == sessionId &&
                    x.Role == InterviewMessageRole.Assistant &&
                    (x.Action == InterviewMessageAction.Question ||
                     x.Action == InterviewMessageAction.FollowUp) &&
                    x.InterviewPlanTopicId != null &&
                    x.CreatedAtUtc <= candidateMessage.CreatedAtUtc &&
                    !_dbContext.InterviewMessages.Any(answer =>
                        answer.Role == InterviewMessageRole.Candidate &&
                        answer.ReplyToMessageId == x.Id))
                .OrderByDescending(x => x.CreatedAtUtc)
                .ThenByDescending(x => x.Id)
                .FirstOrDefaultAsync(cancellationToken);

            if (previousQuestion is not null)
            {
                var savedCandidateMessage =
                    await _dbContext.InterviewMessages.FirstOrDefaultAsync(
                        x => x.Id == candidateMessage.Id,
                        cancellationToken);

                if (savedCandidateMessage is not null)
                {
                    savedCandidateMessage.ReplyToMessageId =
                        previousQuestion.Id;

                    await _dbContext.SaveChangesAsync(cancellationToken);
                }
            }
        }

        // Save the assistant response with its metadata.
        var assistantMessage = await _addAssistantMessageService.AddAsync(
            sessionId,
            new AddAssistantInterviewMessageRequest
            {
                Content = agentResponse.Message,
                Action = action,
                InterviewPlanTopicId = topicId
            },
            cancellationToken);

        if (assistantMessage is null)
        {
            throw new InvalidOperationException(
                "The interview session could not be found.");
        }

        return new SendInterviewMessageResponse
        {
            InterviewSessionId = sessionId,
            CandidateMessageId = candidateMessage.Id,
            AssistantMessage = assistantMessage.Content,
            Action = agentResponse.Action,
            TopicSequence = agentResponse.TopicSequence,
            CreatedAtUtc = assistantMessage.CreatedAtUtc
        };
    }
}
