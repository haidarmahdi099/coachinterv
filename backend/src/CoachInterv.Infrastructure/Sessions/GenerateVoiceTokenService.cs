
using CoachInterv.Application.Features.Sessions.GenerateVoiceToken;
using CoachInterv.Application.Interfaces.Sessions;
using CoachInterv.Domain.Enums;
using CoachInterv.Infrastructure.LiveKit;
using CoachInterv.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CoachInterv.Infrastructure.Sessions;

public class GenerateVoiceTokenService : IGenerateVoiceTokenService
{
    private readonly CoachIntervDbContext _dbContext;
    private readonly ILiveKitTokenGenerator _tokenGenerator;

    public GenerateVoiceTokenService(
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
        var session = await _dbContext.InterviewSessions
            .AsNoTracking()
            .Where(x =>
                x.Id == sessionId &&
                x.InterviewPlan.CandidateProfile.UserId == userId)
            .Select(x => new
            {
                x.Status,
                x.RoomName,
                x.StartedAtUtc,
                x.InterviewPlan.EstimatedDurationMinutes
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (session is null)
            return null;

        if (session.Status != InterviewSessionStatus.InProgress)
        {
            throw new InvalidOperationException(
                "A voice token can only be generated for an in-progress interview.");
        }

        if (session.StartedAtUtc is null || DateTime.UtcNow >= session.StartedAtUtc.Value.AddMinutes(
                session.EstimatedDurationMinutes))
        {
            throw new InvalidOperationException("The interview session has expired.");
        }

        if (string.IsNullOrWhiteSpace(session.RoomName))
        {
            throw new InvalidOperationException(
                "The interview session does not have an assigned LiveKit room.");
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
