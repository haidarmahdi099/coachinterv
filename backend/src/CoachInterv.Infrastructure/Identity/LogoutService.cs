using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;
using CoachInterv.Application.Features.Identity.Logout;
using CoachInterv.Infrastructure.Persistence;
using CoachInterv.Application.Interfaces.Identity;

namespace CoachInterv.Infrastructure.Identity;

public class LogoutService : ILogoutService
{
    private readonly CoachIntervDbContext _dbContext;

    public LogoutService(CoachIntervDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task LogoutAsync(
        Guid userId,
        LogoutRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
            throw new ArgumentException("Refresh token is required.");

        var refreshTokenHash = Convert.ToHexString(
            SHA256.HashData(
                Encoding.UTF8.GetBytes(request.RefreshToken)));

        var refreshToken = await _dbContext.RefreshTokens
            .FirstOrDefaultAsync(
                x => x.TokenHash == refreshTokenHash &&
                     x.UserId == userId,
                cancellationToken);

        if (refreshToken == null || refreshToken.IsRevoked)
            return;

        refreshToken.RevokedAtUtc = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}