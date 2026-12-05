using CoachInterv.Application.Features.CandidateProfiles.GetProfile;

namespace CoachInterv.Application.Interfaces.Identity;

public interface IGetCandidateProfileService
{
    Task<GetCandidateProfileResponse?> GetAsync(
        Guid userId,
        CancellationToken cancellationToken = default);
}