namespace CoachInterv.Application.Features.Discovery.SendMessage;

public class SendDiscoveryMessageResponse
{
    public Guid DiscoverySessionId { get; set; }

    public string AssistantMessage { get; set; } = string.Empty;

    public string Action { get; set; } = string.Empty;

    public string Status { get; set; } = string.Empty;

    public List<string> CompletedFields { get; set; } = [];

    public List<string> MissingFields { get; set; } = [];

    public List<string> NotApplicableFields { get; set; } = [];

    public DateTime CreatedAtUtc { get; set; }

    public DateTime? CompletedAtUtc { get; set; }
}