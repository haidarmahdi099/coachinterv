using CoachInterv.Application.Features.Sessions.CompleteInterviewSession;
using CoachInterv.Application.Interfaces.Sessions;
using CoachInterv.Domain.Enums;
using CoachInterv.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CoachInterv.Infrastructure.Interviews;

public class CompleteInterviewSessionService
    : ICompleteInterviewSessionService
{
    private readonly CoachIntervDbContext _dbContext;

    public CompleteInterviewSessionService(
        CoachIntervDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<CompleteInterviewSessionResponse?> CompleteAsync(
        Guid sessionId,
        Guid userId,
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
                "Only interview sessions with InProgress status can be completed.");
        }

        if (session.StartedAtUtc is null)
        {
            throw new InvalidOperationException(
                "Cannot complete an interview session without a start timestamp.");
        }

        var completedAtUtc = DateTime.UtcNow;

        var expirationTime = session.StartedAtUtc.Value.AddMinutes(
            session.InterviewPlan.EstimatedDurationMinutes);

        // Use the exact expiration timestamp when the
        // candidate completes the interview after its deadline.
        if (completedAtUtc >= expirationTime)
        {
            completedAtUtc = expirationTime;
        }

        var updatedAtUtc = DateTime.UtcNow;

        session.Status = InterviewSessionStatus.Completed;
        session.CompletedAtUtc = completedAtUtc;
        session.UpdatedAtUtc = updatedAtUtc;

        await _dbContext.SaveChangesAsync(cancellationToken);

        return new CompleteInterviewSessionResponse
        {
            Id = session.Id,
            InterviewPlanId = session.InterviewPlanId,
            Status = session.Status.ToString(),
            StartedAtUtc = session.StartedAtUtc.Value,
            CompletedAtUtc = completedAtUtc,
            CreatedAtUtc = session.CreatedAtUtc
        };
    }
}