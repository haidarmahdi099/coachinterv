using CoachInterv.Application.Features.CandidateProfiles.UpdateProfile;
using CoachInterv.Application.Interfaces.Identity;
using CoachInterv.Domain.Entities;
using CoachInterv.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CoachInterv.Infrastructure.CandidateProfile;

public class UpdateCandidateProfileService : IUpdateCandidateProfileService
{
    private readonly CoachIntervDbContext _dbContext;

    public UpdateCandidateProfileService(CoachIntervDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<UpdateCandidateProfileResponse> UpdateAsync(
        Guid userId, UpdateCandidateProfileRequest request,
        CancellationToken cancellationToken = default)
    {
        var profile = await _dbContext.CandidateProfiles.Include(x => x.Skills)
                          .Include(x => x.Projects)
                          .FirstOrDefaultAsync(x => x.UserId == userId, cancellationToken);

        var isNewProfile = profile is null;

        if (isNewProfile)
        {
            profile =
                new CoachInterv.Domain.Entities.CandidateProfile
                {
                    UserId = userId,
                    CreatedAtUtc = DateTime.UtcNow
                };

            _dbContext.CandidateProfiles.Add(profile);
        }

        var professionalTitle = Normalize(request.ProfessionalTitle);
        var currentRole = Normalize(request.CurrentRole);
        var professionalSummary = Normalize(request.ProfessionalSummary);
        var targetRole = Normalize(request.TargetRole);
        var careerGoals = Normalize(request.CareerGoals);

        var basicInformationChanged =
            profile!.ProfessionalTitle != professionalTitle || profile.CurrentRole != currentRole ||
            profile.ProfessionalSummary != professionalSummary ||
            profile.YearsOfExperience != request.YearsOfExperience ||
            profile.TargetRole != targetRole || profile.CareerGoals != careerGoals;

        var updatedSkills = request.Skills is null ? null : NormalizeValues(request.Skills);

        var updatedProjects = request.Projects is null
                                  ? null
                                  : request.Projects
                                        .Select(project => new CandidateProject
                                        {
                                            Name = Normalize(project.Name),
                                            Description = Normalize(project.Description),
                                            Technologies = NormalizeValues(project.Technologies)
                                        })
                                        .ToList();

        var skillsChanged =
            updatedSkills is not null && !AreSkillsEqual(profile.Skills, updatedSkills);

        var projectsChanged =
            updatedProjects is not null && !AreProjectsEqual(profile.Projects, updatedProjects);

        var hasChanges =
            isNewProfile || basicInformationChanged || skillsChanged || projectsChanged;

        if (basicInformationChanged || isNewProfile)
        {
            profile.ProfessionalTitle = professionalTitle;
            profile.CurrentRole = currentRole;
            profile.ProfessionalSummary = professionalSummary;
            profile.YearsOfExperience = request.YearsOfExperience;
            profile.TargetRole = targetRole;
            profile.CareerGoals = careerGoals;
        }

        if (skillsChanged)
        {
            _dbContext.CandidateSkills.RemoveRange(profile.Skills);
            profile.Skills.Clear();

            var newSkills =
                updatedSkills!
                    .Select(skill =>
                                new CandidateSkill
                                {
                                    CandidateProfileId = profile.Id,
                                    CandidateProfile = profile,
                                    Name = skill
                                })
                    .ToList();

            _dbContext.CandidateSkills.AddRange(newSkills);
        }

        if (projectsChanged)
        {
            _dbContext.CandidateProjects.RemoveRange(profile.Projects);
            profile.Projects.Clear();

            var newProjects = updatedProjects!
                                  .Select(project => new CandidateProject
                                  {
                                      CandidateProfileId = profile.Id,
                                      CandidateProfile = profile,
                                      Name = project.Name,
                                      Description = project.Description,
                                      Technologies = project.Technologies.ToList()
                                  })
                                  .ToList();

            _dbContext.CandidateProjects.AddRange(newProjects);
        }

        if (hasChanges && !isNewProfile)
        {
            profile.UpdatedAtUtc = DateTime.UtcNow;
            profile.IsConfirmed = false;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        return new UpdateCandidateProfileResponse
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
                         .Select(skill => new UpdateCandidateSkillResponse
                         {
                             Id = skill.Id,
                             Name = skill.Name
                         })
                         .ToList(),

            Projects =
                profile.Projects
                    .Select(project => new UpdateCandidateProjectResponse
                    {
                        Id = project.Id,
                        Name = project.Name,
                        Description = project.Description,
                        Technologies = project.Technologies.ToList()
                    })
                    .ToList()
        };
    }

    private static string? Normalize(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private static List<string> NormalizeValues(IEnumerable<string> values)
    {
        return values.Select(Normalize)
            .Where(value => value is not null)
            .Select(value => value!)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static bool AreSkillsEqual(IEnumerable<CandidateSkill> currentSkills,
                                       IReadOnlyCollection<string> updatedSkills)
    {
        var current = currentSkills.Select(skill => skill.Name).ToList();

        return current.Count == updatedSkills.Count &&
               current.All(skill =>
                               updatedSkills.Contains(skill, StringComparer.OrdinalIgnoreCase));
    }

    private static bool AreProjectsEqual(IEnumerable<CandidateProject> currentProjects,
                                         IReadOnlyCollection<CandidateProject> updatedProjects)
    {
        var current = currentProjects.ToList();

        if (current.Count != updatedProjects.Count)
        {
            return false;
        }

        var matched = new bool[current.Count];

        foreach (var updatedProject in updatedProjects)
        {
            var found = false;

            for (var i = 0; i < current.Count; i++)
            {
                if (matched[i])
                {
                    continue;
                }

                if (!AreProjectsEqual(current[i], updatedProject))
                {
                    continue;
                }

                matched[i] = true;
                found = true;
                break;
            }

            if (!found)
            {
                return false;
            }
        }

        return true;
    }

    private static bool AreProjectsEqual(CandidateProject current, CandidateProject updated)
    {
        return string.Equals(Normalize(current.Name), Normalize(updated.Name),
                             StringComparison.OrdinalIgnoreCase) &&
               string.Equals(Normalize(current.Description), Normalize(updated.Description),
                             StringComparison.Ordinal) &&
               current.Technologies.Count == updated.Technologies.Count &&
               NormalizeValues(current.Technologies)
                   .All(technology => updated.Technologies.Contains(
                            technology, StringComparer.OrdinalIgnoreCase));
    }
}