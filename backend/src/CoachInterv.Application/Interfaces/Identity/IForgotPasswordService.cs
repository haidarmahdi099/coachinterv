using CoachInterv.Application.Features.Identity.ForgotPassword;

namespace CoachInterv.Application.Interfaces.Identity;

public interface IForgotPasswordService
{
    Task<ForgotPasswordResponse> ForgotPasswordAsync(
        ForgotPasswordRequest request,
        CancellationToken cancellationToken = default);
}