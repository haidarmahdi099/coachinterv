using CoachInterv.Application.Features.Interviews.GenerateInterviewPlan;
using CoachInterv.Application.Interfaces.Interviews;
using CoachInterv.Domain.Entities;
using CoachInterv.Domain.Enums;
using CoachInterv.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CoachInterv.Infrastructure.Interviews;

public class GenerateInterviewPlanService : IGenerateInterviewPlanService
{
    private readonly CoachIntervDbContext _dbContext;
    private readonly IInterviewPlanAgentClient _agentClient;

    public GenerateInterviewPlanService(
        CoachIntervDbContext dbContext,
        IInterviewPlanAgentClient agentClient)
    {
        _dbContext = dbContext;
        _agentClient = agentClient;
    }

    public async Task<GenerateInterviewPlanResponse?> GenerateAsync(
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

        if (!profile.IsConfirmed)
        {
            throw new InvalidOperationException(
                "The candidate must confirm their profile before generating an interview plan.");
        }

        if (string.IsNullOrWhiteSpace(profile.TargetRole))
        {
            throw new InvalidOperationException(
                "A target role is required to generate an interview plan.");
        }

        var agentRequest = new InterviewPlanGenerationAgentRequest
        {
            CandidateProfile = new CandidateProfileAgentInput
            {
                ProfessionalTitle = profile.ProfessionalTitle,
                CurrentRole = profile.CurrentRole,
                ProfessionalSummary = profile.ProfessionalSummary,
                YearsOfExperience = profile.YearsOfExperience,
                TargetRole = profile.TargetRole,
                CareerGoals = profile.CareerGoals,

                Skills = profile.Skills
                    .Select(x => x.Name)
                    .ToList(),

                Projects = profile.Projects
                    .Select(project => new CandidateProjectAgentInput
                    {
                        Name = project.Name,
                        Description = project.Description,
                        Technologies = project.Technologies.ToList()
                    })
                    .ToList()
            }
        };

        var generatedPlan = await _agentClient.GenerateAsync(
            agentRequest,
            cancellationToken);

        ValidateGeneratedPlan(generatedPlan);

        var createdAtUtc = DateTime.UtcNow;

        var interviewPlan = new InterviewPlan
        {
            CandidateProfileId = profile.Id,
            Title = generatedPlan.Title.Trim(),
            TargetRole = profile.TargetRole.Trim(),
            ExperienceLevel = generatedPlan.ExperienceLevel,
            Overview = generatedPlan.Overview.Trim(),
            EstimatedDurationMinutes = 10,
            CreatedAtUtc = createdAtUtc,

            Topics = generatedPlan.Topics
                .OrderBy(x => x.Sequence)
                .Select(topic => new InterviewPlanTopic
                {
                    Name = topic.Name.Trim(),
                    Description = topic.Description.Trim(),
                    Objective = topic.Objective.Trim(),
                    Sequence = topic.Sequence,
                    ExpectedProficiencyLevel =
                        topic.ExpectedProficiencyLevel
                })
                .ToList()
        };

        _dbContext.InterviewPlans.Add(interviewPlan);

        await _dbContext.SaveChangesAsync(cancellationToken);

        return new GenerateInterviewPlanResponse
        {
            Id = interviewPlan.Id,
            Title = interviewPlan.Title,
            TargetRole = interviewPlan.TargetRole,
            ExperienceLevel = interviewPlan.ExperienceLevel,
            Overview = interviewPlan.Overview,
            EstimatedDurationMinutes =
                interviewPlan.EstimatedDurationMinutes,
            CreatedAtUtc = interviewPlan.CreatedAtUtc,

            Topics = interviewPlan.Topics
                .OrderBy(x => x.Sequence)
                .Select(topic => new GeneratedInterviewPlanTopicResponse
                {
                    Id = topic.Id,
                    Name = topic.Name,
                    Description = topic.Description,
                    Objective = topic.Objective,
                    Sequence = topic.Sequence,
                    ExpectedProficiencyLevel =
                        topic.ExpectedProficiencyLevel
                })
                .ToList()
        };
    }

    private static void ValidateGeneratedPlan(
        InterviewPlanGenerationAgentResponse plan)
    {
        if (string.IsNullOrWhiteSpace(plan.Title) ||
            plan.Title.Length > 200)
        {
            throw new InvalidOperationException(
                "The generated interview plan has an invalid title.");
        }

        if (string.IsNullOrWhiteSpace(plan.TargetRole))
        {
            throw new InvalidOperationException(
                "The generated interview plan has no target role.");
        }

        if (!Enum.IsDefined(
                typeof(ExperienceLevel),
                plan.ExperienceLevel))
        {
            throw new InvalidOperationException(
                "The generated interview plan has an invalid experience level.");
        }

        if (string.IsNullOrWhiteSpace(plan.Overview) ||
            plan.Overview.Length > 2000)
        {
            throw new InvalidOperationException(
                "The generated interview plan has an invalid overview.");
        }

        if (plan.EstimatedDurationMinutes != 10)
        {
            throw new InvalidOperationException(
                "The generated interview duration must be exactly 10 minutes.");
        }

        if (plan.Topics is null ||
            plan.Topics.Count is < 3 or > 5)
        {
            throw new InvalidOperationException(
                "The generated interview plan must contain between 3 and 5 topics.");
        }

        var orderedTopics = plan.Topics
            .OrderBy(x => x.Sequence)
            .ToList();

        for (var i = 0; i < orderedTopics.Count; i++)
        {
            var topic = orderedTopics[i];

            if (topic.Sequence != i + 1)
            {
                throw new InvalidOperationException(
                    "Interview topic sequences must be consecutive and start at 1.");
            }

            if (string.IsNullOrWhiteSpace(topic.Name) ||
                topic.Name.Length > 150)
            {
                throw new InvalidOperationException(
                    "An interview topic has an invalid name.");
            }

            if (string.IsNullOrWhiteSpace(topic.Description) ||
                topic.Description.Length > 2000)
            {
                throw new InvalidOperationException(
                    "An interview topic has an invalid description.");
            }

            if (string.IsNullOrWhiteSpace(topic.Objective) ||
                topic.Objective.Length > 1000)
            {
                throw new InvalidOperationException(
                    "An interview topic has an invalid objective.");
            }

            if (topic.ExpectedProficiencyLevel.HasValue &&
                !Enum.IsDefined(
                    typeof(ProficiencyLevel),
                    topic.ExpectedProficiencyLevel.Value))
            {
                throw new InvalidOperationException(
                    "An interview topic has an invalid proficiency level.");
            }
        }
    }
}