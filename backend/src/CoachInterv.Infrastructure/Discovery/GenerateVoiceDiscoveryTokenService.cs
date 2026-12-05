using CoachInterv.Application.Features.Sessions.GenerateVoiceToken;
using CoachInterv.Application.Interfaces.Voice;
using CoachInterv.Domain.Enums;
using CoachInterv.Infrastructure.LiveKit;
using CoachInterv.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CoachInterv.Infrastructure.Discovery;

public class GenerateVoiceDiscoveryTokenService
    : IGenerateVoiceDiscoveryTokenService
{
    private readonly CoachIntervDbContext _dbContext;
    private readonly ILiveKitTokenGenerator _tokenGenerator;

    public GenerateVoiceDiscoveryTokenService(
        CoachIntervDbContext dbContext,
        ILiveKitTokenGenerator tokenGenerator)
    {
        _dbContext = dbContext;
        _tokenGenerator = tokenGenerator;
    }

    public async Task<GenerateVoiceTokenResponse?> GenerateAsync(
        Guid sessionId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var session = await _dbContext.DiscoverySessions
            .AsNoTracking()
            .Where(x =>
                x.Id == sessionId &&
                x.UserId == userId)
            .Select(x => new
            {
                x.Status,
                x.RoomName,
                x.StartedAtUtc
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (session is null)
            return null;

        if (session.Status != DiscoverySessionStatus.InProgress)
        {
            throw new InvalidOperationException(
                "A voice token can only be generated for an in-progress Discovery session.");
        }

        if (session.StartedAtUtc is null || DateTime.UtcNow >= session.StartedAtUtc.Value.AddMinutes(
                Domain.Entities.DiscoverySession.DurationMinutes))
        {
            throw new InvalidOperationException("The Discovery session has expired.");
        }

        if (string.IsNullOrWhiteSpace(session.RoomName))
        {
            throw new InvalidOperationException(
                "The Discovery session does not have an assigned LiveKit room.");
        }

        var participantIdentity = $"candidate-{userId:N}";

        var generatedToken = _tokenGenerator.Generate(
            session.RoomName,
            participantIdentity);

        return new GenerateVoiceTokenResponse
        {
            ServerUrl = generatedToken.ServerUrl,
            Token = generatedToken.Token,
            RoomName = session.RoomName,
            ParticipantIdentity = participantIdentity,
            ExpiresAtUtc = generatedToken.ExpiresAtUtc
        };
    }
}
