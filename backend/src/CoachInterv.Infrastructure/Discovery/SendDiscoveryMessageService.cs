
using CoachInterv.Application.Features.Discovery.AddAssistantMessage;
using CoachInterv.Application.Features.Discovery.AddMessage;
using CoachInterv.Application.Features.Discovery.SendMessage;
using CoachInterv.Application.Interfaces.Discovery;
using CoachInterv.Domain.Entities;
using CoachInterv.Domain.Enums;
using CoachInterv.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CoachInterv.Infrastructure.Discovery;

public class SendDiscoveryMessageService : ISendDiscoveryMessageService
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

    private static readonly HashSet<string> AllowedNotApplicableFields =
    [
        "current_role",
        "projects"
    ];

    private const string TimeoutMessage =
        "Your 10-minute Discovery Interview has ended. I've saved the professional information you shared so far.";

    private readonly CoachIntervDbContext _dbContext;
    private readonly IAddDiscoveryMessageService _addMessageService;
    private readonly IGetDiscoveryMessagesService _getMessagesService;
    private readonly IDiscoveryAgentClient _agentClient;
    private readonly IAddAssistantDiscoveryMessageService
        _addAssistantMessageService;
    private readonly ICompleteDiscoverySessionService
        _completeSessionService;

    public SendDiscoveryMessageService(
        CoachIntervDbContext dbContext,
        IAddDiscoveryMessageService addMessageService,
        IGetDiscoveryMessagesService getMessagesService,
        IDiscoveryAgentClient agentClient,
        IAddAssistantDiscoveryMessageService addAssistantMessageService,
        ICompleteDiscoverySessionService completeSessionService)
    {
        _dbContext = dbContext;
        _addMessageService = addMessageService;
        _getMessagesService = getMessagesService;
        _agentClient = agentClient;
        _addAssistantMessageService = addAssistantMessageService;
        _completeSessionService = completeSessionService;
    }

    public async Task<SendDiscoveryMessageResponse?> SendAsync(
        Guid sessionId,
        Guid userId,
        string content,
        CancellationToken cancellationToken = default)
    {
        var errors = AddDiscoveryMessageRequestValidator.Validate(
            new AddDiscoveryMessageRequest
            {
                Content = content
            });

        if (errors.Count > 0)
        {
            throw new ArgumentException(string.Join("; ", errors));
        }

        // Persist the candidate message first.
        var candidateMessage = await _addMessageService.AddAsync(
            sessionId,
            userId,
            new AddDiscoveryMessageRequest
            {
                Content = content
            },
            cancellationToken);

        if (candidateMessage is null)
            return null;

        var conversation = await _getMessagesService.GetAsync(
            sessionId,
            userId,
            cancellationToken);

        if (conversation is null)
            return null;

        // Retrieve the session and its previously identified fields.
        var session = await _dbContext.DiscoverySessions
            .FirstOrDefaultAsync(
                x => x.Id == sessionId &&
                     x.UserId == userId,
                cancellationToken);

        if (session is null)
            return null;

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

        var agentRequest = new DiscoveryAgentRequest
        {
            DiscoverySessionId = sessionId,

            Messages = conversation.Messages
                .Select(message => new DiscoveryAgentMessage
                {
                    Role = message.Role == "Candidate"
                        ? "user"
                        : "assistant",
                    Content = message.Content
                })
                .ToList(),

            PreviouslyCompletedFields = session.CompletedFields.ToList(),
            RequiredFollowUpFields = session.MissingFields.ToList()
        };

        // Generate the next Discovery response.
        var agentResponse = await _agentClient.SendMessageAsync(
            agentRequest,
            cancellationToken);

        ValidateAgentResponse(agentResponse);

        // Reconcile Gemini's classifications with backend progress.
        ReconcileProgress(
            session,
            agentResponse,
            agentRequest.RequiredFollowUpFields);

        ValidateAgentResponse(agentResponse);

        if (agentResponse.Content.Length > 10000)
        {
            throw new InvalidOperationException(
                "The Discovery Agent returned an excessively long message.");
        }

        var now = DateTime.UtcNow;

        var expirationTime = session.StartedAtUtc.Value.AddMinutes(
            DiscoverySession.DurationMinutes);

        // If the deadline passed while Gemini was responding,
        // complete the session with the available information.
        if (now >= expirationTime)
        {
            return await CompleteOnTimeoutAsync(
                sessionId,
                userId,
                session,
                agentResponse,
                cancellationToken);
        }

        // Normal conversation: save the assistant message and progress.
        if (agentResponse.Action == "continue")
        {
            var assistantMessage = await SaveAssistantResponseAsync(
                session,
                agentResponse,
                cancellationToken);

            return MapResponse(
                sessionId,
                assistantMessage,
                agentResponse,
                DiscoverySessionStatus.InProgress.ToString(),
                null);
        }

        // Gemini believes all required information has been collected.
        // Save the checklist, but DO NOT save its closing message yet.
        await SaveProgressAsync(
            session,
            agentResponse,
            cancellationToken);

        try
        {
            // Extract and validate the actual profile.
            // The final assistant message is saved atomically
            // with the profile and session completion.
            var completionResponse =
                await _completeSessionService.CompleteAsync(
                    sessionId,
                    userId,
                    cancellationToken,
                    agentResponse.Content);

            if (completionResponse is null)
            {
                throw new InvalidOperationException(
                    "The discovery session could not be completed.");
            }

            return new SendDiscoveryMessageResponse
            {
                DiscoverySessionId = sessionId,
                AssistantMessage = agentResponse.Content,
                Action = "ready_to_complete",
                Status = completionResponse.Status,
                CompletedFields = agentResponse.CompletedFields.ToList(),
                MissingFields = agentResponse.MissingFields.ToList(),
                NotApplicableFields =
                    agentResponse.NotApplicableFields.ToList(),
                CreatedAtUtc = completionResponse.CompletedAtUtc,
                CompletedAtUtc = completionResponse.CompletedAtUtc
            };
        }
        catch (DiscoveryProfileIncompleteException exception)
        {
            // Extraction found information that was actually missing.
            // Correct the persisted checklist before asking again.
            var requiredFields = exception.MissingFields
                .Distinct(StringComparer.Ordinal)
                .ToList();

            if (requiredFields.Count == 0 ||
                requiredFields.Any(field => !ValidFields.Contains(field)))
            {
                throw new InvalidOperationException(
                    "Profile extraction returned invalid missing fields.");
            }

            var requiredFieldSet = requiredFields.ToHashSet(
                StringComparer.Ordinal);

            session.CompletedFields = agentResponse.CompletedFields
                .Where(field => !requiredFieldSet.Contains(field))
                .ToList();

            session.MissingFields = requiredFields;

            session.NotApplicableFields = agentResponse.NotApplicableFields
                .Where(field => !requiredFieldSet.Contains(field))
                .ToList();

            session.UpdatedAtUtc = DateTime.UtcNow;

            await _dbContext.SaveChangesAsync(cancellationToken);

            // Ask Gemini to recover only the information extraction missed.
            var followUpRequest = new DiscoveryAgentRequest
            {
                DiscoverySessionId = sessionId,

                Messages = agentRequest.Messages,

                PreviouslyCompletedFields = session.CompletedFields.ToList(),
                RequiredFollowUpFields = requiredFields
            };

            var followUpResponse = await _agentClient.SendMessageAsync(
                followUpRequest,
                cancellationToken);

            ValidateAgentResponse(followUpResponse);

            // Reconcile the follow-up response as well.
            ReconcileProgress(
                session,
                followUpResponse,
                followUpRequest.RequiredFollowUpFields);

            ValidateAgentResponse(followUpResponse);

            // A follow-up response must continue Discovery.
            if (followUpResponse.Action != "continue")
            {
                throw new InvalidOperationException(
                    "The Discovery Agent attempted to complete an incomplete profile.");
            }

            // The extracted missing fields must remain marked as missing
            // until the candidate supplies the required clarification.
            var followUpMissingFields = followUpResponse.MissingFields
                .ToHashSet(StringComparer.Ordinal);

            if (!requiredFieldSet.IsSubsetOf(followUpMissingFields))
            {
                throw new InvalidOperationException(
                    "The Discovery Agent failed to retain the profile fields requiring clarification.");
            }

            // Check the deadline again because Gemini may have taken time.
            if (DateTime.UtcNow >= expirationTime)
            {
                return await CompleteOnTimeoutAsync(
                    sessionId,
                    userId,
                    session,
                    followUpResponse,
                    cancellationToken);
            }

            // Save only the actual follow-up question.
            var followUpAssistantMessage =
                await SaveAssistantResponseAsync(
                    session,
                    followUpResponse,
                    cancellationToken);

            return MapResponse(
                sessionId,
                followUpAssistantMessage,
                followUpResponse,
                DiscoverySessionStatus.InProgress.ToString(),
                null);
        }
    }

    private static void ReconcileProgress(
        DiscoverySession session,
        DiscoveryAgentResponse response,
        List<string> requiredFollowUpFields)
    {
        var requiredFollowUpSet = requiredFollowUpFields
            .ToHashSet(StringComparer.Ordinal);

        if (requiredFollowUpSet.Any(field => !ValidFields.Contains(field)))
        {
            throw new InvalidOperationException(
                "The backend supplied an invalid Discovery follow-up field.");
        }

        var protectedCompletedFields = session.CompletedFields
            .Where(field => !requiredFollowUpSet.Contains(field))
            .ToHashSet(StringComparer.Ordinal);

        var protectedNotApplicableFields = session.NotApplicableFields
            .Where(field => !requiredFollowUpSet.Contains(field))
            .ToHashSet(StringComparer.Ordinal);

        var completedFields = response.CompletedFields
            .ToHashSet(StringComparer.Ordinal);

        var missingFields = response.MissingFields
            .ToHashSet(StringComparer.Ordinal);

        var notApplicableFields = response.NotApplicableFields
            .ToHashSet(StringComparer.Ordinal);

        // Previously completed fields cannot regress unless
        // the backend explicitly requires them to be clarified.
        foreach (var field in protectedCompletedFields)
        {
            completedFields.Add(field);
            missingFields.Remove(field);
            notApplicableFields.Remove(field);
        }

        // Previously not-applicable fields remain so unless
        // the backend explicitly reopens them.
        foreach (var field in protectedNotApplicableFields)
        {
            notApplicableFields.Add(field);
            completedFields.Remove(field);
            missingFields.Remove(field);
        }

        response.CompletedFields = completedFields.ToList();
        response.MissingFields = missingFields.ToList();
        response.NotApplicableFields = notApplicableFields.ToList();

        // Keep the action consistent with the reconciled checklist.
        response.Action = missingFields.Count == 0
            ? "ready_to_complete"
            : "continue";
    }

    private async Task<AddAssistantDiscoveryMessageResponse>
        SaveAssistantResponseAsync(
            DiscoverySession session,
            DiscoveryAgentResponse response,
            CancellationToken cancellationToken)
    {
        await using var transaction =
            await _dbContext.Database.BeginTransactionAsync(
                cancellationToken);

        var assistantMessage = await _addAssistantMessageService.AddAsync(
            session.Id,
            new AddAssistantDiscoveryMessageRequest
            {
                Content = response.Content
            },
            cancellationToken);

        if (assistantMessage is null)
        {
            throw new InvalidOperationException(
                "The discovery session could not be found.");
        }

        session.CompletedFields = response.CompletedFields.ToList();
        session.MissingFields = response.MissingFields.ToList();
        session.NotApplicableFields =
            response.NotApplicableFields.ToList();

        await _dbContext.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return assistantMessage;
    }

    private async Task SaveProgressAsync(
        DiscoverySession session,
        DiscoveryAgentResponse response,
        CancellationToken cancellationToken)
    {
        await using var transaction =
            await _dbContext.Database.BeginTransactionAsync(
                cancellationToken);

        session.CompletedFields = response.CompletedFields.ToList();
        session.MissingFields = response.MissingFields.ToList();
        session.NotApplicableFields =
            response.NotApplicableFields.ToList();

        session.UpdatedAtUtc = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);
    }

    private async Task<SendDiscoveryMessageResponse>
        CompleteOnTimeoutAsync(
            Guid sessionId,
            Guid userId,
            DiscoverySession session,
            DiscoveryAgentResponse agentResponse,
            CancellationToken cancellationToken)
    {
        var completionResponse =
            await _completeSessionService.CompleteAsync(
                sessionId,
                userId,
                cancellationToken,
                TimeoutMessage);

        if (completionResponse is null)
        {
            throw new InvalidOperationException(
                "The expired discovery session could not be completed.");
        }

        return new SendDiscoveryMessageResponse
        {
            DiscoverySessionId = sessionId,
            AssistantMessage = TimeoutMessage,
            Action = agentResponse.Action,
            Status = completionResponse.Status,
            CompletedFields = session.CompletedFields.ToList(),
            MissingFields = session.MissingFields.ToList(),
            NotApplicableFields =
                session.NotApplicableFields.ToList(),
            CreatedAtUtc = completionResponse.CompletedAtUtc,
            CompletedAtUtc = completionResponse.CompletedAtUtc
        };
    }

    private static SendDiscoveryMessageResponse MapResponse(
        Guid sessionId,
        AddAssistantDiscoveryMessageResponse assistantMessage,
        DiscoveryAgentResponse agentResponse,
        string status,
        DateTime? completedAtUtc)
    {
        return new SendDiscoveryMessageResponse
        {
            DiscoverySessionId = sessionId,
            AssistantMessage = assistantMessage.Content,
            Action = agentResponse.Action,
            Status = status,
            CompletedFields = agentResponse.CompletedFields.ToList(),
            MissingFields = agentResponse.MissingFields.ToList(),
            NotApplicableFields =
                agentResponse.NotApplicableFields.ToList(),
            CreatedAtUtc = assistantMessage.CreatedAtUtc,
            CompletedAtUtc = completedAtUtc
        };
    }

    private static void ValidateAgentResponse(
        DiscoveryAgentResponse response)
    {
        if (response is null ||
            string.IsNullOrWhiteSpace(response.Content))
        {
            throw new InvalidOperationException(
                "The Discovery Agent returned an empty response.");
        }

        if (response.Action is not ("continue" or "ready_to_complete"))
        {
            throw new InvalidOperationException(
                "The Discovery Agent returned an invalid action.");
        }

        var completed = response.CompletedFields;
        var missing = response.MissingFields;
        var notApplicable = response.NotApplicableFields;

        if (completed is null || missing is null || notApplicable is null)
        {
            throw new InvalidOperationException(
                "The Discovery Agent returned incomplete field classifications.");
        }

        if (completed.Count != completed.Distinct().Count() ||
            missing.Count != missing.Distinct().Count() ||
            notApplicable.Count != notApplicable.Distinct().Count())
        {
            throw new InvalidOperationException(
                "The Discovery Agent returned duplicate information fields.");
        }

        var completedSet = completed.ToHashSet();
        var missingSet = missing.ToHashSet();
        var notApplicableSet = notApplicable.ToHashSet();

        if (completedSet.Overlaps(missingSet) ||
            completedSet.Overlaps(notApplicableSet) ||
            missingSet.Overlaps(notApplicableSet))
        {
            throw new InvalidOperationException(
                "Discovery information fields cannot belong to multiple classifications.");
        }

        var classifiedFields = completedSet
            .Union(missingSet)
            .Union(notApplicableSet)
            .ToHashSet();

        if (!classifiedFields.SetEquals(ValidFields))
        {
            throw new InvalidOperationException(
                "The Discovery Agent did not classify all required information fields.");
        }

        if (notApplicableSet.Any(
            field => !AllowedNotApplicableFields.Contains(field)))
        {
            throw new InvalidOperationException(
                "The Discovery Agent marked an invalid field as not applicable.");
        }

        if (response.Action == "ready_to_complete" &&
            missingSet.Count > 0)
        {
            throw new InvalidOperationException(
                "Discovery cannot be ready to complete while information is missing.");
        }

        if (response.Action == "continue" &&
            missingSet.Count == 0)
        {
            throw new InvalidOperationException(
                "Discovery should be ready to complete when no information fields are missing.");
        }
    }
}
