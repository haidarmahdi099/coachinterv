using CoachInterv.Application.Features.Identity.Tokens;

namespace CoachInterv.Application.Interfaces.Identity;

public interface IRefreshTokenService
{
    Task<AuthTokenResponse> RefreshAsync(
        RefreshTokenRequest request,
        CancellationToken cancellationToken = default);
}
