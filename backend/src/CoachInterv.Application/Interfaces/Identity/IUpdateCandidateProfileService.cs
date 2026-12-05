using CoachInterv.Application.Features.CandidateProfiles.UpdateProfile;

namespace CoachInterv.Application.Interfaces.Identity;

public interface IUpdateCandidateProfileService
{
    Task<UpdateCandidateProfileResponse> UpdateAsync(
        Guid userId,
        UpdateCandidateProfileRequest request,
        CancellationToken cancellationToken = default);
}