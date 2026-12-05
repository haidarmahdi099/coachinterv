using CoachInterv.Application.Features.Sessions.CreateInterviewSession;
using CoachInterv.Application.Interfaces.Sessions;
using CoachInterv.Domain.Entities;
using CoachInterv.Domain.Enums;
using CoachInterv.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CoachInterv.Infrastructure.Interviews;

public class CreateInterviewSessionService
    : ICreateInterviewSessionService
{
    private readonly CoachIntervDbContext _dbContext;

    public CreateInterviewSessionService(
        CoachIntervDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<CreateInterviewSessionResponse?> CreateAsync(
        Guid interviewPlanId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var planExists = await _dbContext.InterviewPlans
            .AnyAsync(
                x => x.Id == interviewPlanId &&
                     x.CandidateProfile.UserId == userId,
                cancellationToken);

        if (!planExists)
        {
            return null;
        }

        var createdAtUtc = DateTime.UtcNow;

        var session = new InterviewSession
        {
            InterviewPlanId = interviewPlanId,
            Status = InterviewSessionStatus.Created,
            CreatedAtUtc = createdAtUtc
        };

        _dbContext.InterviewSessions.Add(session);

        await _dbContext.SaveChangesAsync(cancellationToken);

        return new CreateInterviewSessionResponse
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