using CoachInterv.Application.Features.Sessions.CompleteInterviewSession;
using CoachInterv.Application.Interfaces.Sessions;
using CoachInterv.Application.Interfaces.Voice;
using CoachInterv.Domain.Enums;
using CoachInterv.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CoachInterv.Infrastructure.Interviews;

public class CompleteInterviewVoiceSessionService : ICompleteInterviewVoiceSessionService
{
    private readonly CoachIntervDbContext _dbContext;
    private readonly ICompleteInterviewSessionService _completeSessionService;

    public CompleteInterviewVoiceSessionService(
        CoachIntervDbContext dbContext,
        ICompleteInterviewSessionService completeSessionService)
    {
        _dbContext = dbContext;
        _completeSessionService = completeSessionService;
    }

    public async Task<CompleteInterviewSessionResponse?> CompleteAsync(
        Guid sessionId,
        CancellationToken cancellationToken = default)
    {
        var session = await _dbContext.InterviewSessions
            .AsNoTracking()
            .Where(x => x.Id == sessionId)
            .Select(x => new
            {
                UserId = (Guid?)x.InterviewPlan.CandidateProfile.UserId,
                x.InterviewPlanId,
                x.Status,
                x.StartedAtUtc,
                x.CompletedAtUtc,
                x.CreatedAtUtc
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (session is null)
            return null;

        if (session.Status == InterviewSessionStatus.Completed)
        {
            return new CompleteInterviewSessionResponse
            {
                Id = sessionId,
                InterviewPlanId = session.InterviewPlanId,
                Status = session.Status.ToString(),
                StartedAtUtc = session.StartedAtUtc ?? session.CreatedAtUtc,
                CompletedAtUtc = session.CompletedAtUtc ?? DateTime.UtcNow,
                CreatedAtUtc = session.CreatedAtUtc
            };
        }

        return session.UserId is null
            ? null
            : await _completeSessionService.CompleteAsync(
                sessionId,
                session.UserId.Value,
                cancellationToken);
    }
}
