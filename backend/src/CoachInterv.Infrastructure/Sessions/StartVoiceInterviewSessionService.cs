using CoachInterv.Application.Features.Sessions.StartVoiceInterviewSession;
using CoachInterv.Application.Interfaces.Sessions;
using CoachInterv.Domain.Enums;
using CoachInterv.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CoachInterv.Infrastructure.Sessions;

public class StartVoiceInterviewSessionService
    : IStartVoiceInterviewSessionService
{
    private readonly CoachIntervDbContext _dbContext;

    public StartVoiceInterviewSessionService(
        CoachIntervDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<StartVoiceInterviewSessionResponse?> StartAsync(
        Guid sessionId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var session = await _dbContext.InterviewSessions
            .AsNoTracking()
            .Where(x =>
                x.Id == sessionId &&
                x.InterviewPlan.CandidateProfile.UserId == userId)
            .Select(x => new
            {
                x.Id,
                x.InterviewPlanId,
                x.Status,
                x.RoomName,
                x.StartedAtUtc,
                x.CreatedAtUtc,
                x.InterviewPlan.EstimatedDurationMinutes
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (session is null)
        {
            return null;
        }

        if (session.Status == InterviewSessionStatus.InProgress)
        {
            if (session.StartedAtUtc is null || string.IsNullOrWhiteSpace(session.RoomName))
            {
                throw new InvalidOperationException(
                    "The active interview session is missing its start time or LiveKit room.");
            }

            var expiresAtUtc = session.StartedAtUtc.Value.AddMinutes(
                session.EstimatedDurationMinutes);
            if (DateTime.UtcNow >= expiresAtUtc)
            {
                throw new InvalidOperationException("The interview session has expired.");
            }

            return new StartVoiceInterviewSessionResponse
            {
                Id = session.Id,
                InterviewPlanId = session.InterviewPlanId,
                Status = session.Status.ToString(),
                RoomName = session.RoomName,
                StartedAtUtc = session.StartedAtUtc.Value,
                CreatedAtUtc = session.CreatedAtUtc
            };
        }

        if (session.Status != InterviewSessionStatus.Created)
        {
            throw new InvalidOperationException(
                "Only interview sessions with Created status can be started.");
        }

        if (session.EstimatedDurationMinutes != 10)
        {
            throw new InvalidOperationException(
                "Interview sessions must have a duration of exactly 10 minutes.");
        }

        var roomName = session.RoomName
            ?? $"coachinterv-interview-{session.Id:N}";

        var startedAtUtc = DateTime.UtcNow;

        var updatedRows = await _dbContext.InterviewSessions
            .Where(x =>
                x.Id == sessionId &&
                x.Status == InterviewSessionStatus.Created)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(
                        x => x.Status,
                        InterviewSessionStatus.InProgress)
                    .SetProperty(
                        x => x.RoomName,
                        roomName)
                    .SetProperty(
                        x => x.StartedAtUtc,
                        startedAtUtc)
                    .SetProperty(
                        x => x.UpdatedAtUtc,
                        startedAtUtc),
                cancellationToken);

        if (updatedRows != 1)
        {
            throw new InvalidOperationException(
                "The interview session has already been started or its status has changed.");
        }

        return new StartVoiceInterviewSessionResponse
        {
            Id = session.Id,
            InterviewPlanId = session.InterviewPlanId,
            Status = InterviewSessionStatus.InProgress.ToString(),
            RoomName = roomName,
            StartedAtUtc = startedAtUtc,
            CreatedAtUtc = session.CreatedAtUtc
        };
    }
}
