namespace CoachInterv.Application.Features.Voice.PersistDiscoveryVoiceMessage;

public class PersistDiscoveryVoiceMessageResponse
{
    public Guid Id { get; set; }

    public Guid DiscoverySessionId { get; set; }

    public string Role { get; set; } = string.Empty;

    public string Content { get; set; } = string.Empty;

    public string EventId { get; set; } = string.Empty;

    public DateTime CreatedAtUtc { get; set; }

    public bool AlreadyPersisted { get; set; }
}