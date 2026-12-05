using CoachInterv.Application.Features.Identity.Tokens;

namespace CoachInterv.Application.Interfaces.Identity;

public interface ITokenService
{
    Task<AuthTokenResponse> GenerateTokensAsync(
        Guid userId,
        string email,
        string username,
        CancellationToken cancellationToken = default);
}
