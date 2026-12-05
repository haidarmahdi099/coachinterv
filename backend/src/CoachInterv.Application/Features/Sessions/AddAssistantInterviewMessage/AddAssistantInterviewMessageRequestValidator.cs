using CoachInterv.Domain.Enums;

namespace CoachInterv.Application.Features.Sessions.AddAssistantInterviewMessage;

public static class AddAssistantInterviewMessageRequestValidator
{
    private const int MaximumContentLength = 10000;

    public static List<string> Validate(
        AddAssistantInterviewMessageRequest request)
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(request.Content))
        {
            errors.Add("Message content is required.");
        }
        else if (request.Content.Length > MaximumContentLength)
        {
            errors.Add(
                $"Message content cannot exceed {MaximumContentLength} characters.");
        }

        if (!Enum.IsDefined(request.Action))
        {
            errors.Add("A valid assistant message action is required.");
        }
        else if (
            request.Action != InterviewMessageAction.Redirect &&
            request.InterviewPlanTopicId is null)
        {
            errors.Add(
                "Technical interview messages must reference an interview topic.");
        }
        else if (
            request.Action == InterviewMessageAction.Redirect &&
            request.InterviewPlanTopicId is not null)
        {
            errors.Add(
                "Redirect messages cannot reference an interview topic.");
        }

        return errors;
    }
}