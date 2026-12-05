using CoachInterv.Application.Features.Identity.ResendVerificationCode;

namespace CoachInterv.Application.Interfaces.Identity;

public interface IResendVerificationCodeService
{
    Task<ResendVerificationCodeResponse> ResendAsync(
        ResendVerificationCodeRequest request,
        CancellationToken cancellationToken = default);
}