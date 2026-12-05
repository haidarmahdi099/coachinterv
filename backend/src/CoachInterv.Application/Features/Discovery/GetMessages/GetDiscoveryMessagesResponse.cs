namespace CoachInterv.Application.Features.Discovery.GetMessages;

public class GetDiscoveryMessagesResponse
{
    public Guid DiscoverySessionId { get; set; }

    public List<DiscoveryMessageItemResponse> Messages { get; set; } = [];
}

public class DiscoveryMessageItemResponse
{
    public Guid Id { get; set; }

    public string Role { get; set; } = string.Empty;

    public string Content { get; set; } = string.Empty;

    public DateTime CreatedAtUtc { get; set; }
}