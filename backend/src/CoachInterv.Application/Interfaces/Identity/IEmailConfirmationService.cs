using CoachInterv.Application.Features.Identity.VerifyEmail;

namespace CoachInterv.Application.Interfaces.Identity;

public interface IEmailConfirmationService
{
    Task<VerifyEmailResponse> VerifyAsync(
        VerifyEmailRequest request,
        CancellationToken cancellationToken = default);
}
