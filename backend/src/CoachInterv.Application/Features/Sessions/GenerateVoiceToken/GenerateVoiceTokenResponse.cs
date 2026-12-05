namespace CoachInterv.Application.Features.Sessions.GenerateVoiceToken;

public class GenerateVoiceTokenResponse
{
    public string ServerUrl { get; set; } = string.Empty;

    public string Token { get; set; } = string.Empty;

    public string RoomName { get; set; } = string.Empty;

    public string ParticipantIdentity { get; set; } = string.Empty;

    public DateTime ExpiresAtUtc { get; set; }
}