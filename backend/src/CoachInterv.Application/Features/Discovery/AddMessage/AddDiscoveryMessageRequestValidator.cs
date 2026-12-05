namespace CoachInterv.Application.Features.Discovery.AddMessage;

public static class AddDiscoveryMessageRequestValidator
{
    private const int MaximumContentLength = 10000;

    public static List<string> Validate(AddDiscoveryMessageRequest request)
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

        return errors;
    }
}