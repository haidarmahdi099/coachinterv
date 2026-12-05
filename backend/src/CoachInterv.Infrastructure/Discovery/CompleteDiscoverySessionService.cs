
using CoachInterv.Application.Features.CandidateProfiles.UpdateProfile;
using CoachInterv.Application.Features.Discovery.CompleteSession;
using CoachInterv.Application.Features.Discovery.ExtractProfile;
using CoachInterv.Application.Features.Discovery.SendMessage;
using CoachInterv.Application.Interfaces.Discovery;
using CoachInterv.Domain.Entities;
using CoachInterv.Domain.Enums;
using CoachInterv.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
namespace CoachInterv.Infrastructure.Discovery;

public class CompleteDiscoverySessionService
    : ICompleteDiscoverySessionService
{
    private readonly CoachIntervDbContext _dbContext;
    private readonly IGetDiscoveryMessagesService _getMessagesService;
    private readonly IDiscoveryAgentClient _discoveryAgentClient;

    public CompleteDiscoverySessionService(
        CoachIntervDbContext dbContext,
        IGetDiscoveryMessagesService getMessagesService,
        IDiscoveryAgentClient discoveryAgentClient)
    {
        _dbContext = dbContext;
        _getMessagesService = getMessagesService;
        _discoveryAgentClient = discoveryAgentClient;
    }

    public async Task<CompleteDiscoverySessionResponse?> CompleteAsync(
    Guid sessionId,
    Guid userId,
    CancellationToken cancellationToken = default,
    string? completionMessage = null)
    {
        // Capture when completion was requested.
        var completionRequestedAtUtc = DateTime.UtcNow;

        var session = await _dbContext.DiscoverySessions
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.Id == sessionId &&
                     x.UserId == userId,
                cancellationToken);

        if (session is null)
        {
            return null;
        }

        if (session.Status != DiscoverySessionStatus.InProgress)
        {
            throw new InvalidOperationException(
                "Only discovery sessions with InProgress status can be completed.");
        }

        if (session.StartedAtUtc is null)
        {
            throw new InvalidOperationException(
                "The discovery session has no start timestamp.");
        }

        // Calculate the actual completion timestamp.
        var expirationTime = session.StartedAtUtc.Value.AddMinutes(
            DiscoverySession.DurationMinutes);

        var completedAtUtc = completionRequestedAtUtc >= expirationTime
            ? expirationTime
            : completionRequestedAtUtc;

        var isExpired = completionRequestedAtUtc >= expirationTime;

        // Early completion requires a complete information checklist.
        // Expired sessions are allowed to produce partial profiles.
        if (!isExpired)
        {
            ValidateDiscoveryProgress(session);
        }

        // Retrieve the complete conversation.
        var conversation = await _getMessagesService.GetAsync(
            sessionId,
            userId,
            cancellationToken);

        if (conversation is null)
        {
            return null;
        }

        if (conversation.Messages.Count == 0)
        {
            throw new InvalidOperationException(
                "Cannot complete a discovery session without messages.");
        }

        // Build the profile extraction request.
        var extractionRequest = new CandidateProfileExtractionRequest
        {
            DiscoverySessionId = sessionId,

            Conversation = conversation.Messages
                .Select(message => new DiscoveryAgentMessage
                {
                    Role = message.Role ==
                           DiscoveryMessageRole.Candidate.ToString()
                        ? "user"
                        : "assistant",

                    Content = message.Content
                })
                .ToList()
        };

        // Extract candidate information using Gemini.
        var extractedProfile =
            await _discoveryAgentClient.ExtractCandidateProfileAsync(
                extractionRequest,
                cancellationToken);

        if (extractedProfile is null)
        {
            throw new InvalidOperationException(
                "The Discovery Agent returned an empty candidate profile.");
        }
        // Recheck the deadline after Gemini extraction.
        // Extraction itself may take the session beyond its deadline.
        var completionProcessedAtUtc = DateTime.UtcNow;

        isExpired = completionProcessedAtUtc >= expirationTime;

        completedAtUtc = isExpired
            ? expirationTime
            : completionRequestedAtUtc;

        // Early completion requires a complete extracted profile.
        // If the deadline passed during extraction, allow partial completion.
        if (!isExpired)
        {
            var missingProfileFields = GetMissingProfileFields(
                extractedProfile,
                session.NotApplicableFields);

            if (missingProfileFields.Count > 0)
            {
                throw new DiscoveryProfileIncompleteException(
                    missingProfileFields);
            }
        }

        // Retrieve the existing candidate profile.
        var profile = await _dbContext.CandidateProfiles
            .Include(x => x.Skills)
            .Include(x => x.Projects)
            .FirstOrDefaultAsync(
                x => x.UserId == userId,
                cancellationToken);

        var isNewProfile = profile is null;

        if (isNewProfile)
        {
            profile = new CoachInterv.Domain.Entities.CandidateProfile
            {
                UserId = userId,
                CreatedAtUtc = DateTime.UtcNow
            };

            _dbContext.CandidateProfiles.Add(profile);
        }

        // Update candidate profile information.
        profile!.ProfessionalTitle = extractedProfile.ProfessionalTitle;
        profile.CurrentRole = extractedProfile.CurrentRole;
        profile.ProfessionalSummary = extractedProfile.ProfessionalSummary;
        profile.YearsOfExperience = extractedProfile.YearsOfExperience;
        profile.TargetRole = extractedProfile.TargetRole;
        profile.CareerGoals = extractedProfile.CareerGoals;

        if (!isNewProfile)
        {
            profile.UpdatedAtUtc = DateTime.UtcNow;
        }

        // Replace previous skills with the latest discovery results.
        _dbContext.CandidateSkills.RemoveRange(profile.Skills);
        profile.Skills.Clear();

        var newSkills = extractedProfile.Skills
            .Select(skill => skill.Trim())
            .Where(skill => !string.IsNullOrWhiteSpace(skill))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(skill => new CandidateSkill
            {
                CandidateProfileId = profile.Id,
                CandidateProfile = profile,
                Name = skill
            })
            .ToList();

        // Replace previous projects with the latest discovery results.
        _dbContext.CandidateProjects.RemoveRange(profile.Projects);
        profile.Projects.Clear();

        var newProjects = extractedProfile.Projects
            .Select(project => new CandidateProject
            {
                CandidateProfileId = profile.Id,
                CandidateProfile = profile,
                Name = project.Name?.Trim(),
                Description = project.Description?.Trim(),

                Technologies = project.Technologies
                    .Select(technology => technology.Trim())
                    .Where(technology => !string.IsNullOrWhiteSpace(technology))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList()
            })
            .ToList();

        // Validate extracted skills.
        if (newSkills.Any(x =>
            string.IsNullOrWhiteSpace(x.Name) ||
            x.Name.Length > 150))
        {
            throw new InvalidOperationException(
                "The extracted profile contains an invalid skill.");
        }

        // Validate extracted projects.
        if (newProjects.Any(x =>
            string.IsNullOrWhiteSpace(x.Name) ||
            x.Name.Length > 150 ||
            x.Description?.Length > 2000 ||
            x.Technologies.Any(string.IsNullOrWhiteSpace)))
        {
            throw new InvalidOperationException(
                "The extracted profile contains an invalid project.");
        }

        _dbContext.CandidateSkills.AddRange(newSkills);
        _dbContext.CandidateProjects.AddRange(newProjects);

        // Validate profile information.
        if (profile.YearsOfExperience.HasValue)
        {
            var profileValidationRequest =
                new UpdateCandidateProfileRequest
                {
                    ProfessionalTitle = profile.ProfessionalTitle,
                    CurrentRole = profile.CurrentRole,
                    ProfessionalSummary = profile.ProfessionalSummary,
                    YearsOfExperience = profile.YearsOfExperience.Value,
                    TargetRole = profile.TargetRole,
                    CareerGoals = profile.CareerGoals
                };

            var validationErrors =
                UpdateCandidateProfileRequestValidator.Validate(
                    profileValidationRequest);

            if (validationErrors.Count > 0)
            {
                throw new InvalidOperationException(
                    string.Join("; ", validationErrors));
            }
        }

        // Persist profile changes and session completion atomically.
        await using var transaction =
            await _dbContext.Database.BeginTransactionAsync(
                cancellationToken);

        var updatedAtUtc = DateTime.UtcNow;

        // Atomically ensure only one completion request succeeds.
        var updatedRows = await _dbContext.DiscoverySessions
            .Where(x =>
                x.Id == sessionId &&
                x.UserId == userId &&
                x.Status == DiscoverySessionStatus.InProgress)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(
                        x => x.Status,
                        DiscoverySessionStatus.Completed)
                    .SetProperty(
                        x => x.CompletedAtUtc,
                        completedAtUtc)
                    .SetProperty(
                        x => x.UpdatedAtUtc,
                        updatedAtUtc),
                cancellationToken);

        if (updatedRows != 1)
        {
            throw new InvalidOperationException(
                "The discovery session has already been completed or its status has changed.");
        }

        // Save the final assistant message only after the extracted
        // profile has passed validation.
        if (completionMessage is not null)
        {
            if (string.IsNullOrWhiteSpace(completionMessage) ||
                completionMessage.Length > 10000)
            {
                throw new InvalidOperationException(
                    "The final Discovery message is invalid.");
            }

            _dbContext.DiscoveryMessages.Add(new DiscoveryMessage
            {
                DiscoverySessionId = sessionId,
                Role = DiscoveryMessageRole.Assistant,
                Content = completionMessage.Trim(),
                CreatedAtUtc = updatedAtUtc
            });
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return new CompleteDiscoverySessionResponse
        {
            Id = session.Id,
            Status = DiscoverySessionStatus.Completed.ToString(),
            StartedAtUtc = session.StartedAtUtc.Value,
            CompletedAtUtc = completedAtUtc,
            CreatedAtUtc = session.CreatedAtUtc
        };
    }


    private static void ValidateDiscoveryProgress(
    DiscoverySession session)
    {
        var validFields = new HashSet<string>(
            [
                "professional_title",
            "current_role",
            "years_of_experience",
            "professional_summary",
            "target_role",
            "career_goals",
            "skills",
            "projects"
            ],
            StringComparer.Ordinal);

        var allowedNotApplicableFields = new HashSet<string>(
            [
                "current_role",
            "projects"
            ],
            StringComparer.Ordinal);

        var completed = session.CompletedFields.ToHashSet(
            StringComparer.Ordinal);

        var missing = session.MissingFields.ToHashSet(
            StringComparer.Ordinal);

        var notApplicable = session.NotApplicableFields.ToHashSet(
            StringComparer.Ordinal);

        if (completed.Count != session.CompletedFields.Count ||
            missing.Count != session.MissingFields.Count ||
            notApplicable.Count != session.NotApplicableFields.Count)
        {
            throw new InvalidOperationException(
                "Discovery contains duplicate information classifications.");
        }

        if (completed.Overlaps(missing) ||
            completed.Overlaps(notApplicable) ||
            missing.Overlaps(notApplicable))
        {
            throw new InvalidOperationException(
                "Discovery information classifications overlap.");
        }

        var classifiedFields = completed
            .Union(missing)
            .Union(notApplicable)
            .ToHashSet(StringComparer.Ordinal);

        if (!classifiedFields.SetEquals(validFields))
        {
            throw new InvalidOperationException(
                "The Discovery information checklist is incomplete.");
        }

        if (notApplicable.Any(
            field => !allowedNotApplicableFields.Contains(field)))
        {
            throw new InvalidOperationException(
                "Discovery contains an invalid not-applicable field.");
        }

        if (missing.Count > 0)
        {
            throw new InvalidOperationException(
                "Discovery cannot be completed while information is missing: " +
                string.Join(", ", missing));
        }
    }

    private static List<string> GetMissingProfileFields(
        CandidateProfileExtractionResponse extractedProfile,
        List<string> notApplicableFields)
    {
        var missing = new List<string>();

        bool currentRoleNotApplicable =
            notApplicableFields.Contains("current_role");

        bool projectsNotApplicable =
            notApplicableFields.Contains("projects");

        if (string.IsNullOrWhiteSpace(
            extractedProfile.ProfessionalTitle))
        {
            missing.Add("professional_title");
        }

        if (!currentRoleNotApplicable &&
            string.IsNullOrWhiteSpace(extractedProfile.CurrentRole))
        {
            missing.Add("current_role");
        }

        if (!extractedProfile.YearsOfExperience.HasValue)
        {
            missing.Add("years_of_experience");
        }

        if (string.IsNullOrWhiteSpace(
            extractedProfile.ProfessionalSummary))
        {
            missing.Add("professional_summary");
        }

        if (string.IsNullOrWhiteSpace(
            extractedProfile.TargetRole))
        {
            missing.Add("target_role");
        }

        if (string.IsNullOrWhiteSpace(
            extractedProfile.CareerGoals))
        {
            missing.Add("career_goals");
        }

        if (extractedProfile.Skills.Count == 0 ||
            extractedProfile.Skills.All(
                string.IsNullOrWhiteSpace))
        {
            missing.Add("skills");
        }

        var hasValidProject = extractedProfile.Projects.Any(
            project =>
                !string.IsNullOrWhiteSpace(project.Name) &&
                !string.IsNullOrWhiteSpace(project.Description) &&
                project.Technologies is not null &&
                project.Technologies.Any(
                    technology => !string.IsNullOrWhiteSpace(technology)));

        if (!projectsNotApplicable && !hasValidProject)
        {
            missing.Add("projects");
        }

        return missing;
    }
}
