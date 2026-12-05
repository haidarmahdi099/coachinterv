
using CoachInterv.Application.Features.Voice.PersistInterviewVoiceMessage;
using CoachInterv.Application.Interfaces.Voice;
using CoachInterv.Domain.Entities;
using CoachInterv.Domain.Enums;
using CoachInterv.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CoachInterv.Infrastructure.Interviews;

public class PersistInterviewVoiceMessageService
    : IPersistInterviewVoiceMessageService
{
    private readonly CoachIntervDbContext _dbContext;

    public PersistInterviewVoiceMessageService(
        CoachIntervDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<PersistInterviewVoiceMessageResponse?> PersistAsync(
        Guid sessionId,
        PersistInterviewVoiceMessageRequest request,
        CancellationToken cancellationToken = default)
    {
        var errors =
            PersistInterviewVoiceMessageRequestValidator.Validate(request);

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
            return null;

        // Idempotency: return an existing message when LiveKit retries an event.
        var existingMessage = await _dbContext.InterviewMessages
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.InterviewSessionId == sessionId &&
                     x.VoiceEventId == request.EventId,
                cancellationToken);

        if (existingMessage is not null)
        {
            return MapResponse(existingMessage, true);
        }

        var closingAssistantMessage =
            session.Status == InterviewSessionStatus.Completed &&
            request.Role == InterviewMessageRole.Assistant &&
            session.CompletedAtUtc is not null &&
            DateTime.UtcNow <= session.CompletedAtUtc.Value.AddSeconds(30);

        if (session.Status != InterviewSessionStatus.InProgress &&
            !closingAssistantMessage)
        {
            throw new InvalidOperationException(
                "Voice messages can only be added to InProgress interview sessions.");
        }

        if (session.StartedAtUtc is null)
        {
            throw new InvalidOperationException(
                "The interview session has no start timestamp.");
        }

        // Validate assistant topic ownership.
        if (request.Role == InterviewMessageRole.Assistant &&
            request.Action != InterviewMessageAction.Redirect)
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

        // Candidate answers must reference an actual question or follow-up
        // belonging to this same interview session.
        if (request.Role == InterviewMessageRole.Candidate &&
            request.ReplyToMessageId.HasValue)
        {
            var questionExists = await _dbContext.InterviewMessages
                .AnyAsync(
                    x => x.Id == request.ReplyToMessageId.Value &&
                         x.InterviewSessionId == sessionId &&
                         x.Role == InterviewMessageRole.Assistant &&
                         (x.Action == InterviewMessageAction.Question ||
                          x.Action == InterviewMessageAction.FollowUp),
                    cancellationToken);

            if (!questionExists)
            {
                throw new InvalidOperationException(
                    "The candidate reply must reference a valid question or follow-up from this interview session.");
            }
        }

        var createdAtUtc = DateTime.UtcNow;

        var expirationTime = session.StartedAtUtc.Value.AddMinutes(
            session.InterviewPlan.EstimatedDurationMinutes);

        if (!closingAssistantMessage && createdAtUtc >= expirationTime)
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
            Role = request.Role,
            Action = request.Action,
            InterviewPlanTopicId = request.InterviewPlanTopicId,
            ReplyToMessageId = request.ReplyToMessageId,
            Content = request.Content.Trim(),
            VoiceEventId = request.EventId,
            CreatedAtUtc = createdAtUtc
        };

        session.UpdatedAtUtc = createdAtUtc;

        _dbContext.InterviewMessages.Add(message);

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // A concurrent worker request may have persisted this event.
            _dbContext.Entry(message).State = EntityState.Detached;

            var duplicate = await _dbContext.InterviewMessages
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    x => x.InterviewSessionId == sessionId &&
                         x.VoiceEventId == request.EventId,
                    cancellationToken);

            if (duplicate is null)
                throw;

            return MapResponse(duplicate, true);
        }

        return MapResponse(message, false);
    }

    private static PersistInterviewVoiceMessageResponse MapResponse(
        InterviewMessage message,
        bool alreadyPersisted)
    {
        return new PersistInterviewVoiceMessageResponse
        {
            Id = message.Id,
            InterviewSessionId = message.InterviewSessionId,
            Role = message.Role.ToString(),
            Content = message.Content,
            Action = message.Action?.ToString(),
            InterviewPlanTopicId = message.InterviewPlanTopicId,
            ReplyToMessageId = message.ReplyToMessageId,
            EventId = message.VoiceEventId ?? string.Empty,
            CreatedAtUtc = message.CreatedAtUtc,
            AlreadyPersisted = alreadyPersisted
        };
    }
}
