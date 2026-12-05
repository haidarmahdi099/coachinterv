using CoachInterv.Application.Features.Voice.GetInterviewVoiceContext;
using CoachInterv.Application.Interfaces.Voice;
using CoachInterv.Domain.Enums;
using CoachInterv.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CoachInterv.Infrastructure.Interviews;

public class GetInterviewVoiceContextService : IGetInterviewVoiceContextService
{
    private readonly CoachIntervDbContext _dbContext;

    public GetInterviewVoiceContextService(CoachIntervDbContext dbContext) =>
        _dbContext = dbContext;

    public async Task<GetInterviewVoiceContextResponse?> GetAsync(
        Guid sessionId,
        CancellationToken cancellationToken = default)
    {
        var session = await _dbContext.InterviewSessions
            .AsNoTracking()
            .Where(x => x.Id == sessionId)
            .Select(x => new
            {
                x.Id,
                x.Status,
                x.StartedAtUtc,
                Plan = x.InterviewPlan,
                Profile = x.InterviewPlan.CandidateProfile
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (session is null)
            return null;

        if (session.Status != InterviewSessionStatus.InProgress ||
            session.StartedAtUtc is null ||
            DateTime.UtcNow >= session.StartedAtUtc.Value.AddMinutes(
                session.Plan.EstimatedDurationMinutes))
        {
            throw new InvalidOperationException("The interview session is not active.");
        }

        return new GetInterviewVoiceContextResponse
        {
            SessionId = session.Id,
            Status = session.Status.ToString(),
            TargetRole = session.Plan.TargetRole,
            ProfessionalTitle = session.Profile.ProfessionalTitle,
            CurrentRole = session.Profile.CurrentRole,
            ProfessionalSummary = session.Profile.ProfessionalSummary,
            YearsOfExperience = session.Profile.YearsOfExperience,
            Skills = await _dbContext.CandidateSkills
                .AsNoTracking()
                .Where(x => x.CandidateProfileId == session.Plan.CandidateProfileId)
                .OrderBy(x => x.Name)
                .Select(x => x.Name)
                .ToListAsync(cancellationToken),
            Projects = await _dbContext.CandidateProjects
                .AsNoTracking()
                .Where(x => x.CandidateProfileId == session.Plan.CandidateProfileId)
                .OrderBy(x => x.Name)
                .Select(x => x.Name ?? string.Empty)
                .ToListAsync(cancellationToken),
            Topics = await _dbContext.InterviewPlanTopics
                .AsNoTracking()
                .Where(x => x.InterviewPlanId == session.Plan.Id)
                .OrderBy(x => x.Sequence)
                .Select(x => new InterviewVoiceTopic
                {
                    Id = x.Id,
                    Name = x.Name,
                    Description = x.Description,
                    Objective = x.Objective,
                    Sequence = x.Sequence
                })
                .ToListAsync(cancellationToken)
        };
    }
}
