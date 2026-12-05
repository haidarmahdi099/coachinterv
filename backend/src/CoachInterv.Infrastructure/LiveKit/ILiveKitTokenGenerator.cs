namespace CoachInterv.Infrastructure.LiveKit;

public record LiveKitGeneratedToken(
    string ServerUrl,
    string Token,
    DateTime ExpiresAtUtc);

public interface ILiveKitTokenGenerator
{
    LiveKitGeneratedToken Generate(
        string roomName,
        string participantIdentity);
}