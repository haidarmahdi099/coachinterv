using CoachInterv.Application.Features.Voice.PersistDiscoveryVoiceMessage;
using CoachInterv.Application.Interfaces.Voice;
using CoachInterv.Domain.Entities;
using CoachInterv.Domain.Enums;
using CoachInterv.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CoachInterv.Infrastructure.Discovery;

public class PersistDiscoveryVoiceMessageService
    : IPersistDiscoveryVoiceMessageService
{
    private readonly CoachIntervDbContext _dbContext;

    public PersistDiscoveryVoiceMessageService(
        CoachIntervDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<PersistDiscoveryVoiceMessageResponse?> PersistAsync(
        Guid sessionId,
        PersistDiscoveryVoiceMessageRequest request,
        CancellationToken cancellationToken = default)
    {
        var errors =
            PersistDiscoveryVoiceMessageRequestValidator.Validate(request);

        if (errors.Count > 0)
        {
            throw new ArgumentException(string.Join("; ", errors));
        }

        var session = await _dbContext.DiscoverySessions
            .FirstOrDefaultAsync(
                x => x.Id == sessionId,
                cancellationToken);

        if (session is null)
            return null;

        // Check for an existing event before checking session status.
        // This allows retries to succeed even if the session has since ended.
        var existingMessage = await _dbContext.DiscoveryMessages
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.DiscoverySessionId == sessionId &&
                     x.VoiceEventId == request.EventId,
                cancellationToken);

        if (existingMessage is not null)
        {
            return MapResponse(existingMessage, true);
        }

        var closingAssistantMessage =
            session.Status == DiscoverySessionStatus.Completed &&
            request.Role == DiscoveryMessageRole.Assistant &&
            session.CompletedAtUtc is not null &&
            DateTime.UtcNow <= session.CompletedAtUtc.Value.AddSeconds(30);

        if (session.Status != DiscoverySessionStatus.InProgress &&
            !closingAssistantMessage)
        {
            throw new InvalidOperationException(
                "Voice messages can only be added to InProgress discovery sessions.");
        }

        if (session.StartedAtUtc is null)
        {
            throw new InvalidOperationException(
                "The discovery session has no start timestamp.");
        }

        var createdAtUtc = DateTime.UtcNow;

        var expirationTime = session.StartedAtUtc.Value.AddMinutes(
            DiscoverySession.DurationMinutes);

        if (!closingAssistantMessage && createdAtUtc >= expirationTime)
        {
            throw new InvalidOperationException(
                "The discovery session has expired. No additional messages are accepted.");
        }

        var message = new DiscoveryMessage
        {
            DiscoverySessionId = sessionId,
            Role = request.Role,
            Content = request.Content.Trim(),
            VoiceEventId = request.EventId,
            CreatedAtUtc = createdAtUtc
        };

        session.UpdatedAtUtc = createdAtUtc;

        _dbContext.DiscoveryMessages.Add(message);

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // Another worker request may have persisted this event
            // between our initial lookup and SaveChangesAsync.
            _dbContext.Entry(message).State = EntityState.Detached;

            var duplicate = await _dbContext.DiscoveryMessages
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    x => x.DiscoverySessionId == sessionId &&
                         x.VoiceEventId == request.EventId,
                    cancellationToken);

            if (duplicate is null)
                throw;

            return MapResponse(duplicate, true);
        }

        return MapResponse(message, false);
    }

    private static PersistDiscoveryVoiceMessageResponse MapResponse(
        DiscoveryMessage message,
        bool alreadyPersisted)
    {
        return new PersistDiscoveryVoiceMessageResponse
        {
            Id = message.Id,
            DiscoverySessionId = message.DiscoverySessionId,
            Role = message.Role.ToString(),
            Content = message.Content,
            EventId = message.VoiceEventId ?? string.Empty,
            CreatedAtUtc = message.CreatedAtUtc,
            AlreadyPersisted = alreadyPersisted
        };
    }
}
