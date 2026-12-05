namespace CoachInterv.Application.Features.Discovery.StartSession;

public class StartDiscoverySessionResponse
{
    public Guid Id { get; set; }

    public string Status { get; set; } = string.Empty;

    public DateTime StartedAtUtc { get; set; }

    public DateTime? CompletedAtUtc { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public StartDiscoveryMessageResponse AssistantMessage { get; set; } = null!;
}

public class StartDiscoveryMessageResponse
{
    public Guid Id { get; set; }

    public string Role { get; set; } = string.Empty;

    public string Content { get; set; } = string.Empty;

    public DateTime CreatedAtUtc { get; set; }
}