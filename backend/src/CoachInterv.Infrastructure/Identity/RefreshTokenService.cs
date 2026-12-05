
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;
using CoachInterv.Application.Features.Identity.Tokens;
using CoachInterv.Infrastructure.Persistence;
using CoachInterv.Application.Interfaces.Identity;

namespace CoachInterv.Infrastructure.Identity;

public class RefreshTokenService : IRefreshTokenService
{
    private readonly CoachIntervDbContext _dbContext;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ITokenService _tokenService;

    public RefreshTokenService(
        CoachIntervDbContext dbContext,
        UserManager<ApplicationUser> userManager,
        ITokenService tokenService)
    {
        _dbContext = dbContext;
        _userManager = userManager;
        _tokenService = tokenService;
    }

    public async Task<AuthTokenResponse> RefreshAsync(
        RefreshTokenRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            throw new ArgumentException("Refresh token is required.");
        }

        // Hash the submitted refresh token.
        var submittedHash = Convert.ToHexString(
            SHA256.HashData(
                Encoding.UTF8.GetBytes(request.RefreshToken)));

        // Find the stored token.
        var storedToken = await _dbContext.RefreshTokens
            .FirstOrDefaultAsync(
                x => x.TokenHash == submittedHash,
                cancellationToken);

        if (storedToken is null ||
            storedToken.IsRevoked ||
            storedToken.ExpiresAtUtc <= DateTime.UtcNow)
        {
            throw new UnauthorizedAccessException(
                "Invalid or expired refresh token.");
        }

        var user = await _userManager.FindByIdAsync(
            storedToken.UserId.ToString());

        if (user is null || !user.IsActive || !user.EmailConfirmed)
        {
            throw new UnauthorizedAccessException(
                "This account cannot be authenticated.");
        }

        // Generate a replacement token pair.
        var newTokens = await _tokenService.GenerateTokensAsync(
            user.Id,
            user.Email!,
            user.UserName!,
            cancellationToken);

        // Revoke the old refresh token.
        storedToken.RevokedAtUtc = DateTime.UtcNow;
        storedToken.ReplacedByTokenHash = Convert.ToHexString(
            SHA256.HashData(
                Encoding.UTF8.GetBytes(newTokens.RefreshToken)));

        await _dbContext.SaveChangesAsync(cancellationToken);

        return newTokens;
    }
}
