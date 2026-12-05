using CoachInterv.Application.Features.Identity.ResetPassword;

namespace CoachInterv.Application.Interfaces.Identity;

public interface IResetPasswordService
{
    Task<ResetPasswordResponse> ResetPasswordAsync(
        ResetPasswordRequest request,
        CancellationToken cancellationToken = default);
}