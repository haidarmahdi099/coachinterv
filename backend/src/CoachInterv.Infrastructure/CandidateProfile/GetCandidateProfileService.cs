using CoachInterv.Application.Features.CandidateProfiles.GetProfile;
using CoachInterv.Application.Interfaces.Identity;
using CoachInterv.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CoachInterv.Infrastructure.CandidateProfile;

public class GetCandidateProfileService : IGetCandidateProfileService
{
    private readonly CoachIntervDbContext _dbContext;

    public GetCandidateProfileService(CoachIntervDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<GetCandidateProfileResponse?> GetAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var profile = await _dbContext.CandidateProfiles
            .AsNoTracking()
            .Include(x => x.Skills)
            .Include(x => x.Projects)
            .FirstOrDefaultAsync(
                x => x.UserId == userId,
                cancellationToken);

        if (profile is null)
        {
            return null;
        }

        return new GetCandidateProfileResponse
        {
            Id = profile.Id,
            ProfessionalTitle = profile.ProfessionalTitle,
            CurrentRole = profile.CurrentRole,
            ProfessionalSummary = profile.ProfessionalSummary,
            YearsOfExperience = profile.YearsOfExperience,
            TargetRole = profile.TargetRole,
            CareerGoals = profile.CareerGoals,
            IsConfirmed = profile.IsConfirmed,
            CreatedAtUtc = profile.CreatedAtUtc,
            UpdatedAtUtc = profile.UpdatedAtUtc,

            Skills = profile.Skills
                .Select(skill => new CandidateSkillResponse
                {
                    Id = skill.Id,
                    Name = skill.Name
                })
                .ToList(),

            Projects = profile.Projects
                .Select(project => new CandidateProjectResponse
                {
                    Id = project.Id,
                    Name = project.Name,
                    Description = project.Description,
                    Technologies = project.Technologies.ToList()
                })
                .ToList()
        };
    }
}