using CoachInterv.Application.Features.Sessions.CancelInterviewSession;
using CoachInterv.Application.Interfaces.Sessions;
using CoachInterv.Domain.Enums;
using CoachInterv.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CoachInterv.Infrastructure.Interviews;

public class CancelInterviewSessionService
    : ICancelInterviewSessionService
{
    private readonly CoachIntervDbContext _dbContext;

    public CancelInterviewSessionService(
        CoachIntervDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<CancelInterviewSessionResponse?> CancelAsync(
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
            return null;

        if (session.Status != InterviewSessionStatus.Created &&
            session.Status != InterviewSessionStatus.InProgress)
        {
            throw new InvalidOperationException(
                "Only interview sessions with Created or InProgress status can be cancelled.");
        }

        var cancelledAtUtc = DateTime.UtcNow;

        // Check whether an InProgress session has already expired.
        if (session.Status == InterviewSessionStatus.InProgress)
        {
            if (session.StartedAtUtc is null)
            {
                throw new InvalidOperationException(
                    "The interview session has no start timestamp.");
            }

            var expirationTime = session.StartedAtUtc.Value.AddMinutes(
                session.InterviewPlan.EstimatedDurationMinutes);

            if (cancelledAtUtc >= expirationTime)
            {
                session.Status = InterviewSessionStatus.Completed;
                session.CompletedAtUtc = expirationTime;
                session.UpdatedAtUtc = cancelledAtUtc;

                await _dbContext.SaveChangesAsync(cancellationToken);

                throw new InvalidOperationException(
                    "The interview duration has expired. The session has been completed and cannot be cancelled.");
            }
        }

        session.Status = InterviewSessionStatus.Cancelled;
        session.UpdatedAtUtc = cancelledAtUtc;

        await _dbContext.SaveChangesAsync(cancellationToken);

        return new CancelInterviewSessionResponse
        {
            Id = session.Id,
            InterviewPlanId = session.InterviewPlanId,
            Status = session.Status.ToString(),
            StartedAtUtc = session.StartedAtUtc,
            CompletedAtUtc = session.CompletedAtUtc,
            CreatedAtUtc = session.CreatedAtUtc
        };
    }
}
