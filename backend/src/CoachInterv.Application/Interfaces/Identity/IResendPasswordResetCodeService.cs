using CoachInterv.Application.Features.Identity.ResendPasswordResetCode;

namespace CoachInterv.Application.Interfaces.Identity;

public interface IResendPasswordResetCodeService
{
    Task<ResendPasswordResetCodeResponse> ResendAsync(
        ResendPasswordResetCodeRequest request,
        CancellationToken cancellationToken = default);
}