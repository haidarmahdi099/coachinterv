
using CoachInterv.Application.Features.Voice.UpdateDiscoveryVoiceProgress;
using CoachInterv.Application.Interfaces.Discovery;
using CoachInterv.Application.Interfaces.Voice;
using CoachInterv.Domain.Enums;
using CoachInterv.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CoachInterv.Infrastructure.Discovery;

public class UpdateDiscoveryVoiceProgressService
    : IUpdateDiscoveryVoiceProgressService
{
    private static readonly HashSet<string> ValidFields =
    [
        "professional_title",
        "current_role",
        "years_of_experience",
        "professional_summary",
        "target_role",
        "career_goals",
        "skills",
        "projects"
    ];

    private readonly CoachIntervDbContext _dbContext;
    private readonly ICompleteDiscoverySessionService _completeSessionService;

    public UpdateDiscoveryVoiceProgressService(
        CoachIntervDbContext dbContext,
        ICompleteDiscoverySessionService completeSessionService)
    {
        _dbContext = dbContext;
        _completeSessionService = completeSessionService;
    }

    public async Task<UpdateDiscoveryVoiceProgressResponse?> UpdateAsync(
        Guid sessionId,
        UpdateDiscoveryVoiceProgressRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var errors = UpdateDiscoveryVoiceProgressRequestValidator.Validate(
            request);

        if (errors.Count > 0)
        {
            throw new ArgumentException(string.Join("; ", errors));
        }

        var session = await _dbContext.DiscoverySessions
            .FirstOrDefaultAsync(
                x => x.Id == sessionId,
                cancellationToken);

        if (session is null)
            return null;

        if (session.Status == DiscoverySessionStatus.Completed)
        {
            return MapResponse(session, readyToComplete: true);
        }

        if (session.Status != DiscoverySessionStatus.InProgress)
        {
            throw new InvalidOperationException(
                "The discovery session is no longer active.");
        }

        if (session.StartedAtUtc is null)
        {
            throw new InvalidOperationException(
                "The discovery session has no start timestamp.");
        }

        var expirationTime = session.StartedAtUtc.Value.AddMinutes(
            Domain.Entities.DiscoverySession.DurationMinutes);

        if (DateTime.UtcNow >= expirationTime)
        {
            throw new InvalidOperationException(
                "The discovery session has expired.");
        }

        var requiredFollowUpFields = session.MissingFields
            .ToHashSet(StringComparer.Ordinal);

        if (requiredFollowUpFields.Any(
            field => !ValidFields.Contains(field)))
        {
            throw new InvalidOperationException(
                "The backend contains an invalid Discovery follow-up field.");
        }

        var completedFields = request.CompletedFields
            .ToHashSet(StringComparer.Ordinal);

        var missingFields = request.MissingFields
            .ToHashSet(StringComparer.Ordinal);

        var notApplicableFields = request.NotApplicableFields
            .ToHashSet(StringComparer.Ordinal);

        var protectedCompletedFields = session.CompletedFields
            .Where(field => !requiredFollowUpFields.Contains(field))
            .ToHashSet(StringComparer.Ordinal);

        var protectedNotApplicableFields = session.NotApplicableFields
            .Where(field => !requiredFollowUpFields.Contains(field))
            .ToHashSet(StringComparer.Ordinal);

        foreach (var field in protectedCompletedFields)
        {
            completedFields.Add(field);
            missingFields.Remove(field);
            notApplicableFields.Remove(field);
        }

        foreach (var field in protectedNotApplicableFields)
        {
            notApplicableFields.Add(field);
            completedFields.Remove(field);
            missingFields.Remove(field);
        }

        session.CompletedFields = completedFields.ToList();
        session.MissingFields = missingFields.ToList();
        session.NotApplicableFields = notApplicableFields.ToList();
        session.UpdatedAtUtc = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);

        if (session.MissingFields.Count > 0)
        {
            return MapResponse(session);
        }

        try
        {
            var completionResponse =
                await _completeSessionService.CompleteAsync(
                    session.Id,
                    session.UserId,
                    cancellationToken);

            if (completionResponse is null)
            {
                throw new InvalidOperationException(
                    "The discovery session could not be completed.");
            }

            return MapResponse(session, readyToComplete: true);
        }
        catch (DiscoveryProfileIncompleteException exception)
        {
            var requiredFields = exception.MissingFields
                .Distinct(StringComparer.Ordinal)
                .ToList();

            if (requiredFields.Count == 0 ||
                requiredFields.Any(field => !ValidFields.Contains(field)))
            {
                throw new InvalidOperationException(
                    "Profile extraction returned invalid missing fields.");
            }

            var requiredFieldSet = requiredFields
                .ToHashSet(StringComparer.Ordinal);

            session.CompletedFields = session.CompletedFields
                .Where(field => !requiredFieldSet.Contains(field))
                .ToList();

            session.NotApplicableFields = session.NotApplicableFields
                .Where(field => !requiredFieldSet.Contains(field))
                .ToList();

            session.MissingFields = requiredFields;
            session.UpdatedAtUtc = DateTime.UtcNow;

            await _dbContext.SaveChangesAsync(cancellationToken);

            return MapResponse(session);
        }
    }

    private static UpdateDiscoveryVoiceProgressResponse MapResponse(
        Domain.Entities.DiscoverySession session,
        bool readyToComplete = false)
    {
        return new UpdateDiscoveryVoiceProgressResponse
        {
            DiscoverySessionId = session.Id,
            CompletedFields = session.CompletedFields.ToList(),
            MissingFields = session.MissingFields.ToList(),
            NotApplicableFields = session.NotApplicableFields.ToList(),
            ReadyToComplete = readyToComplete
        };
    }
}
