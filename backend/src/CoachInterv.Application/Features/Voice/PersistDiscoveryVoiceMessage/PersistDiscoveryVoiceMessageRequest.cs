using CoachInterv.Domain.Enums;

namespace CoachInterv.Application.Features.Voice.PersistDiscoveryVoiceMessage;

public class PersistDiscoveryVoiceMessageRequest
{
    public string EventId { get; set; } = string.Empty;

    public DiscoveryMessageRole Role { get; set; }

    public string Content { get; set; } = string.Empty;
}