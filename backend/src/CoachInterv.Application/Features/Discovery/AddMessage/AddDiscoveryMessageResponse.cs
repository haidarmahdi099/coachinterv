namespace CoachInterv.Application.Features.Discovery.AddMessage;

public class AddDiscoveryMessageResponse
{
    public Guid Id { get; set; }

    public Guid DiscoverySessionId { get; set; }

    public string Role { get; set; } = string.Empty;

    public string Content { get; set; } = string.Empty;

    public DateTime CreatedAtUtc { get; set; }
}