namespace CoachInterv.Application.Features.Voice.PersistDiscoveryVoiceMessage;

public static class PersistDiscoveryVoiceMessageRequestValidator
{
    private const int MaximumContentLength = 10000;
    private const int MaximumEventIdLength = 150;

    public static List<string> Validate(
        PersistDiscoveryVoiceMessageRequest request)
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(request.EventId))
            errors.Add("Voice event ID is required.");
        else if (request.EventId.Length > MaximumEventIdLength)
            errors.Add($"Voice event ID cannot exceed {MaximumEventIdLength} characters.");

        if (!Enum.IsDefined(request.Role))
            errors.Add("A valid Discovery message role is required.");

        if (string.IsNullOrWhiteSpace(request.Content))
            errors.Add("Message content is required.");
        else if (request.Content.Length > MaximumContentLength)
            errors.Add($"Message content cannot exceed {MaximumContentLength} characters.");

        return errors;
    }
}