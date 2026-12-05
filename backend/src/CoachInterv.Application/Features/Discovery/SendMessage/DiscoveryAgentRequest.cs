
namespace CoachInterv.Application.Features.Discovery.SendMessage;

public class DiscoveryAgentRequest
{
    public Guid DiscoverySessionId { get; set; }

    public List<DiscoveryAgentMessage> Messages { get; set; } = [];

    public List<string> PreviouslyCompletedFields { get; set; } = [];

    public List<string> RequiredFollowUpFields { get; set; } = [];
}

public class DiscoveryAgentMessage
{
    public string Role { get; set; } = string.Empty;

    public string Content { get; set; } = string.Empty;
}
