using Livekit.Server.Sdk.Dotnet;
using Microsoft.Extensions.Options;

namespace CoachInterv.Infrastructure.LiveKit;

public class LiveKitTokenGenerator : ILiveKitTokenGenerator
{
    public const string AgentName = "coachinterv_voice";

    private static readonly TimeSpan TokenLifetime =
        TimeSpan.FromMinutes(15);

    private readonly LiveKitOptions _options;

    public LiveKitTokenGenerator(
        IOptions<LiveKitOptions> options)
    {
        _options = options.Value;
    }

    public LiveKitGeneratedToken Generate(
        string roomName,
        string participantIdentity)
    {
        if (string.IsNullOrWhiteSpace(roomName))
            throw new ArgumentException("Room name is required.");

        if (string.IsNullOrWhiteSpace(participantIdentity))
            throw new ArgumentException("Participant identity is required.");

        var expiresAtUtc = DateTime.UtcNow.Add(TokenLifetime);

        var grants = new VideoGrants
        {
            RoomJoin = true,
            Room = roomName,

            CanPublish = true,
            CanPublishSources =
            [
                TrackSource.Microphone.ToString().ToLowerInvariant()
            ],

            CanPublishData = false,
            CanSubscribe = true,
            CanSubscribeMetrics = false,

            RoomAdmin = false,
            RoomCreate = false,
            RoomList = false,
            RoomRecord = false
        };

        var token = new AccessToken(
                _options.ApiKey,
                _options.ApiSecret)
            .WithIdentity(participantIdentity)
            .WithGrants(grants)
            .WithRoomConfig(new RoomConfiguration
            {
                Agents =
                {
                    new RoomAgentDispatch
                    {
                        AgentName = AgentName
                    }
                }
            })
            .WithExpiration(expiresAtUtc)
            .ToJwt();

        return new LiveKitGeneratedToken(
    _options.Url,
    token,
    expiresAtUtc);
    }
}
