
using CoachInterv.Application.Features.Discovery.AddAssistantMessage;
using CoachInterv.Application.Interfaces.Discovery;
using CoachInterv.Domain.Entities;
using CoachInterv.Domain.Enums;
using CoachInterv.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CoachInterv.Infrastructure.Discovery;

public class AddAssistantDiscoveryMessageService
    : IAddAssistantDiscoveryMessageService
{
    private readonly CoachIntervDbContext _dbContext;

    public AddAssistantDiscoveryMessageService(
        CoachIntervDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<AddAssistantDiscoveryMessageResponse?> AddAsync(
        Guid sessionId,
        AddAssistantDiscoveryMessageRequest request,
        CancellationToken cancellationToken = default)
    {
        var errors =
            AddAssistantDiscoveryMessageRequestValidator.Validate(request);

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

        if (session.Status != DiscoverySessionStatus.InProgress)
        {
            throw new InvalidOperationException(
                "Assistant messages can only be added to InProgress discovery sessions.");
        }

        if (session.StartedAtUtc is null)
        {
            throw new InvalidOperationException(
                "The discovery session has no start timestamp.");
        }

        var createdAtUtc = DateTime.UtcNow;

        var expirationTime = session.StartedAtUtc.Value.AddMinutes(
            DiscoverySession.DurationMinutes);

        // Prevent Gemini from responding after the deadline.
        if (createdAtUtc >= expirationTime)
        {
            throw new InvalidOperationException(
                "The discovery session has expired. No additional messages are accepted.");
        }

        var message = new DiscoveryMessage
        {
            DiscoverySessionId = sessionId,
            Role = DiscoveryMessageRole.Assistant,
            Content = request.Content.Trim(),
            CreatedAtUtc = createdAtUtc
        };

        session.UpdatedAtUtc = createdAtUtc;

        _dbContext.DiscoveryMessages.Add(message);

        await _dbContext.SaveChangesAsync(cancellationToken);

        return new AddAssistantDiscoveryMessageResponse
        {
            Id = message.Id,
            DiscoverySessionId = message.DiscoverySessionId,
            Role = message.Role.ToString(),
            Content = message.Content,
            CreatedAtUtc = message.CreatedAtUtc
        };
    }
}
