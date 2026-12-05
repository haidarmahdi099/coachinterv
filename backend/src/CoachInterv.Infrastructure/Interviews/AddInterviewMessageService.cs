using CoachInterv.Application.Features.Sessions.AddInterviewMessage;
using CoachInterv.Application.Interfaces.Sessions;
using CoachInterv.Domain.Entities;
using CoachInterv.Domain.Enums;
using CoachInterv.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CoachInterv.Infrastructure.Interviews;

public class AddInterviewMessageService : IAddInterviewMessageService
{
    private readonly CoachIntervDbContext _dbContext;

    public AddInterviewMessageService(CoachIntervDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<AddInterviewMessageResponse?> AddAsync(
        Guid sessionId,
        Guid userId,
        AddInterviewMessageRequest request,
        CancellationToken cancellationToken = default)
    {
        var session = await _dbContext.InterviewSessions
            .Include(x => x.InterviewPlan)
            .FirstOrDefaultAsync(
                x => x.Id == sessionId &&
                     x.InterviewPlan.CandidateProfile.UserId == userId,
                cancellationToken);

        if (session is null)
        {
            return null;
        }

        if (session.Status != InterviewSessionStatus.InProgress)
        {
            throw new InvalidOperationException(
                "Messages can only be added to InProgress interview sessions.");
        }

        if (session.StartedAtUtc is null)
        {
            throw new InvalidOperationException(
                "The interview session has no start timestamp.");
        }

        var createdAtUtc = DateTime.UtcNow;

        var expirationTime = session.StartedAtUtc.Value.AddMinutes(
            session.InterviewPlan.EstimatedDurationMinutes);

        if (createdAtUtc >= expirationTime)
        {
            session.Status = InterviewSessionStatus.Completed;
            session.CompletedAtUtc = expirationTime;
            session.UpdatedAtUtc = DateTime.UtcNow;

            await _dbContext.SaveChangesAsync(cancellationToken);

            throw new InvalidOperationException(
                "The interview duration has expired. The session has been completed.");
        }

        var message = new InterviewMessage
        {
            InterviewSessionId = sessionId,
            Role = InterviewMessageRole.Candidate,
            Content = request.Content.Trim(),
            CreatedAtUtc = createdAtUtc
        };

        _dbContext.InterviewMessages.Add(message);

        await _dbContext.SaveChangesAsync(cancellationToken);

        return new AddInterviewMessageResponse
        {
            Id = message.Id,
            InterviewSessionId = message.InterviewSessionId,
            Role = message.Role.ToString(),
            Content = message.Content,
            ReplyToMessageId = message.ReplyToMessageId,
            CreatedAtUtc = message.CreatedAtUtc
        };
    }
}