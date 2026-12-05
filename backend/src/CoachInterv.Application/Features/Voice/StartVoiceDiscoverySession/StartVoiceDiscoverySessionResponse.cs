namespace CoachInterv.Application.Features.Voice.StartVoiceDiscoverySession;

public class StartVoiceDiscoverySessionResponse
{
    public Guid Id { get; set; }

    public string Status { get; set; } = string.Empty;

    public string RoomName { get; set; } = string.Empty;

    public DateTime StartedAtUtc { get; set; }

    public DateTime CreatedAtUtc { get; set; }
}