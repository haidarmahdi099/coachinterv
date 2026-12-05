
using CoachInterv.Application.Features.Discovery.AddMessage;
using CoachInterv.Application.Interfaces.Discovery;
using CoachInterv.Domain.Entities;
using CoachInterv.Domain.Enums;
using CoachInterv.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CoachInterv.Infrastructure.Discovery;

public class AddDiscoveryMessageService : IAddDiscoveryMessageService
{
    private readonly CoachIntervDbContext _dbContext;

    public AddDiscoveryMessageService(CoachIntervDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<AddDiscoveryMessageResponse?> AddAsync(
        Guid sessionId,
        Guid userId,
        AddDiscoveryMessageRequest request,
        CancellationToken cancellationToken = default)
    {
        var errors = AddDiscoveryMessageRequestValidator.Validate(request);

        if (errors.Count > 0)
        {
            throw new ArgumentException(string.Join("; ", errors));
        }

        var session = await _dbContext.DiscoverySessions
            .FirstOrDefaultAsync(
                x => x.Id == sessionId && x.UserId == userId,
                cancellationToken);

        if (session is null)
            return null;

        if (session.Status != DiscoverySessionStatus.InProgress)
        {
            throw new InvalidOperationException(
                "Messages can only be added to InProgress discovery sessions.");
        }

        if (session.StartedAtUtc is null)
        {
            throw new InvalidOperationException(
                "The discovery session has no start timestamp.");
        }

        var createdAtUtc = DateTime.UtcNow;

        var expirationTime = session.StartedAtUtc.Value.AddMinutes(
            DiscoverySession.DurationMinutes);

        // Complete expired sessions instead of accepting new messages.
        if (createdAtUtc >= expirationTime)
        {
            throw new InvalidOperationException(
                "The discovery session has expired. No additional messages are accepted.");
        }

        var message = new DiscoveryMessage
        {
            DiscoverySessionId = sessionId,
            Role = DiscoveryMessageRole.Candidate,
            Content = request.Content.Trim(),
            CreatedAtUtc = createdAtUtc
        };

        session.UpdatedAtUtc = createdAtUtc;

        _dbContext.DiscoveryMessages.Add(message);

        await _dbContext.SaveChangesAsync(cancellationToken);

        return new AddDiscoveryMessageResponse
        {
            Id = message.Id,
            DiscoverySessionId = message.DiscoverySessionId,
            Role = message.Role.ToString(),
            Content = message.Content,
            CreatedAtUtc = message.CreatedAtUtc
        };
    }
}
