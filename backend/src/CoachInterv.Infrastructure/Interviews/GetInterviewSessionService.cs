using CoachInterv.Application.Features.Sessions.GetInterviewSession;
using CoachInterv.Application.Interfaces.Sessions;
using CoachInterv.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CoachInterv.Infrastructure.Interviews;

public class GetInterviewSessionService : IGetInterviewSessionService
{
    private readonly CoachIntervDbContext _dbContext;

    public GetInterviewSessionService(CoachIntervDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<GetInterviewSessionResponse?> GetAsync(
        Guid sessionId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var session = await _dbContext.InterviewSessions
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.Id == sessionId &&
                     x.InterviewPlan.CandidateProfile.UserId == userId,
                cancellationToken);

        if (session is null)
        {
            return null;
        }

        return new GetInterviewSessionResponse
        {
            Id = session.Id,
            InterviewPlanId = session.InterviewPlanId,
            Status = session.Status.ToString(),
            RoomName = session.RoomName,
            StartedAtUtc = session.StartedAtUtc,
            CompletedAtUtc = session.CompletedAtUtc,
            CreatedAtUtc = session.CreatedAtUtc,
            UpdatedAtUtc = session.UpdatedAtUtc
        };
    }
}