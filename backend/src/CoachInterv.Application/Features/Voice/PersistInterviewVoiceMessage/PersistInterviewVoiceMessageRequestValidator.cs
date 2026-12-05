using CoachInterv.Domain.Enums;

namespace CoachInterv.Application.Features.Voice.PersistInterviewVoiceMessage;

public static class PersistInterviewVoiceMessageRequestValidator
{
    private const int MaximumContentLength = 10000;
    private const int MaximumEventIdLength = 150;

    public static List<string> Validate(
        PersistInterviewVoiceMessageRequest request)
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(request.EventId))
            errors.Add("Voice event ID is required.");
        else if (request.EventId.Length > MaximumEventIdLength)
            errors.Add($"Voice event ID cannot exceed {MaximumEventIdLength} characters.");

        if (!Enum.IsDefined(request.Role))
        {
            errors.Add("A valid interview message role is required.");
        }

        if (string.IsNullOrWhiteSpace(request.Content))
            errors.Add("Message content is required.");
        else if (request.Content.Length > MaximumContentLength)
            errors.Add($"Message content cannot exceed {MaximumContentLength} characters.");

        if (request.Role == InterviewMessageRole.Candidate)
        {
            if (request.Action is not null)
                errors.Add("Candidate messages cannot specify an assistant action.");

            if (request.InterviewPlanTopicId is not null)
                errors.Add("Candidate messages cannot specify an interview topic.");
        }
        else if (request.Role == InterviewMessageRole.Assistant)
        {
            if (request.ReplyToMessageId is not null)
                errors.Add("Assistant messages cannot specify a candidate reply reference.");

            if (request.Action is null ||
                !Enum.IsDefined(request.Action.Value))
            {
                errors.Add("A valid assistant message action is required.");
            }
            else if (
                request.Action != InterviewMessageAction.Redirect &&
                request.InterviewPlanTopicId is null)
            {
                errors.Add("Question and FollowUp messages must reference an interview topic.");
            }
            else if (
                request.Action == InterviewMessageAction.Redirect &&
                request.InterviewPlanTopicId is not null)
            {
                errors.Add("Redirect messages cannot reference an interview topic.");
            }
        }

        return errors;
    }
}