using CoachInterv.Domain.Enums;

namespace CoachInterv.Domain.Entities;

public class DiscoveryMessage
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid DiscoverySessionId { get; set; }

    public DiscoveryMessageRole Role { get; set; }

    public string Content { get; set; } = string.Empty;

    public string? VoiceEventId { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}