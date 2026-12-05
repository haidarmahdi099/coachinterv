
using CoachInterv.Application.Features.Sessions.AddAssistantInterviewMessage;
using CoachInterv.Application.Interfaces.Sessions;
using CoachInterv.Domain.Entities;
using CoachInterv.Domain.Enums;
using CoachInterv.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CoachInterv.Infrastructure.Interviews;

public class AddAssistantInterviewMessageService
    : IAddAssistantInterviewMessageService
{
    private readonly CoachIntervDbContext _dbContext;

    public AddAssistantInterviewMessageService(
        CoachIntervDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<AddAssistantInterviewMessageResponse?> AddAsync(
        Guid sessionId,
        AddAssistantInterviewMessageRequest request,
        CancellationToken cancellationToken = default)
    {
        var errors =
            AddAssistantInterviewMessageRequestValidator.Validate(request);

        if (errors.Count > 0)
        {
            throw new ArgumentException(string.Join("; ", errors));
        }

        var session = await _dbContext.InterviewSessions
            .Include(x => x.InterviewPlan)
            .FirstOrDefaultAsync(
                x => x.Id == sessionId,
                cancellationToken);

        if (session is null)
        {
            return null;
        }

        if (session.Status != InterviewSessionStatus.InProgress)
        {
            throw new InvalidOperationException(
                "Assistant messages can only be added to InProgress interview sessions.");
        }

        if (session.StartedAtUtc is null)
        {
            throw new InvalidOperationException(
                "The interview session has no start timestamp.");
        }

        // Validate that technical messages reference
        // a topic belonging to this session's interview plan.
        if (request.Action != InterviewMessageAction.Redirect)
        {
            var topicExists = await _dbContext.InterviewPlanTopics
                .AnyAsync(
                    x => x.Id == request.InterviewPlanTopicId!.Value &&
                         x.InterviewPlanId == session.InterviewPlanId,
                    cancellationToken);

            if (!topicExists)
            {
                throw new InvalidOperationException(
                    "The specified interview topic does not belong to this interview plan.");
            }
        }

        var createdAtUtc = DateTime.UtcNow;

        var expirationTime = session.StartedAtUtc.Value.AddMinutes(
            session.InterviewPlan.EstimatedDurationMinutes);

        if (createdAtUtc >= expirationTime)
        {
            session.Status = InterviewSessionStatus.Completed;
            session.CompletedAtUtc = expirationTime;
            session.UpdatedAtUtc = createdAtUtc;

            await _dbContext.SaveChangesAsync(cancellationToken);

            throw new InvalidOperationException(
                "The interview duration has expired. The session has been completed.");
        }

        var message = new InterviewMessage
        {
            InterviewSessionId = sessionId,
            Role = InterviewMessageRole.Assistant,
            Action = request.Action,
            InterviewPlanTopicId = request.InterviewPlanTopicId,
            Content = request.Content.Trim(),
            CreatedAtUtc = createdAtUtc
        };

        _dbContext.InterviewMessages.Add(message);

        await _dbContext.SaveChangesAsync(cancellationToken);

        return new AddAssistantInterviewMessageResponse
        {
            Id = message.Id,
            InterviewSessionId = message.InterviewSessionId,
            Role = message.Role.ToString(),
            Content = message.Content,
            Action = message.Action!.Value.ToString(),
            InterviewPlanTopicId = message.InterviewPlanTopicId,
            CreatedAtUtc = message.CreatedAtUtc
        };
    }
}
