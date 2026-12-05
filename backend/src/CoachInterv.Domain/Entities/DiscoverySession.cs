using CoachInterv.Domain.Enums;

namespace CoachInterv.Domain.Entities;

public class DiscoverySession
{
    public Guid Id { get; set; } = Guid.NewGuid();

    // Owner of this discovery session
    public Guid UserId { get; set; }
    public const int DurationMinutes = 10;

    // Session lifecycle
    public DiscoverySessionStatus Status { get; set; }
        = DiscoverySessionStatus.Created;

    // LiveKit integration
    public string? RoomName { get; set; }

    // Conversation information
    public DateTime? StartedAtUtc { get; set; }

    public DateTime? CompletedAtUtc { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAtUtc { get; set; }

    // Latest information completeness assessment from Discovery.
    public List<string> CompletedFields { get; set; } = [];

    public List<string> MissingFields { get; set; } = [];

    public List<string> NotApplicableFields { get; set; } = [];
}