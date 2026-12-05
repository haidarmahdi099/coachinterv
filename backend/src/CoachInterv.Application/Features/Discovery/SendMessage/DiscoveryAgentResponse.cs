namespace CoachInterv.Application.Features.Discovery.SendMessage;

public class DiscoveryAgentResponse
{
    public string Content { get; set; } = string.Empty;

    public string Action { get; set; } = string.Empty;

    public List<string> CompletedFields { get; set; } = [];

    public List<string> MissingFields { get; set; } = [];

    public List<string> NotApplicableFields { get; set; } = [];
}