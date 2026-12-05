using CoachInterv.Application.Features.CandidateProfiles.ConfirmProfile;

namespace CoachInterv.Application.Interfaces.CandidateProfile;

public interface IConfirmCandidateProfileService
{
    Task<ConfirmCandidateProfileResponse?> ConfirmAsync(
        Guid userId,
        CancellationToken cancellationToken = default);
}