using CoachInterv.Application.Features.CandidateProfiles.ConfirmProfile;
using CoachInterv.Application.Interfaces.CandidateProfile;
using CoachInterv.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CoachInterv.Infrastructure.CandidateProfile;

public class ConfirmCandidateProfileService : IConfirmCandidateProfileService
{
    private readonly CoachIntervDbContext _dbContext;

    public ConfirmCandidateProfileService(CoachIntervDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<ConfirmCandidateProfileResponse?> ConfirmAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var profile = await _dbContext.CandidateProfiles
            .FirstOrDefaultAsync(
                x => x.UserId == userId,
                cancellationToken);

        if (profile is null)
        {
            return null;
        }

        if (!profile.IsConfirmed)
        {
            profile.IsConfirmed = true;
            profile.UpdatedAtUtc = DateTime.UtcNow;

            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        return new ConfirmCandidateProfileResponse
        {
            Id = profile.Id,
            IsConfirmed = profile.IsConfirmed
        };
    }
}