
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using CoachInterv.Application.Features.Identity.Tokens;
using CoachInterv.Domain.Entities;
using CoachInterv.Infrastructure.Persistence;
using CoachInterv.Application.Interfaces.Identity;

namespace CoachInterv.Infrastructure.Authentication;

public class JwtTokenService : ITokenService
{
    private readonly CoachIntervDbContext _dbContext;
    private readonly JwtOptions _options;

    public JwtTokenService(
        CoachIntervDbContext dbContext,
        IConfiguration configuration)
    {
        _dbContext = dbContext;

        _options = new JwtOptions
        {
            Secret = configuration["JWT_SECRET"] ?? string.Empty,
            Issuer = configuration["JWT_ISSUER"] ?? string.Empty,
            Audience = configuration["JWT_AUDIENCE"] ?? string.Empty,
            AccessTokenMinutes = int.TryParse(
                configuration["JWT_ACCESS_TOKEN_MINUTES"], out var accessMinutes)
                ? accessMinutes : 15,
            RefreshTokenDays = int.TryParse(
                configuration["JWT_REFRESH_TOKEN_DAYS"], out var refreshDays)
                ? refreshDays : 7
        };

        if (string.IsNullOrWhiteSpace(_options.Secret) ||
            string.IsNullOrWhiteSpace(_options.Issuer) ||
            string.IsNullOrWhiteSpace(_options.Audience))
        {
            throw new InvalidOperationException(
                "JWT configuration is incomplete.");
        }

        if (Convert.FromBase64String(_options.Secret).Length < 32)
        {
            throw new InvalidOperationException(
                "JWT secret must contain at least 32 bytes.");
        }
    }

    public async Task<AuthTokenResponse> GenerateTokensAsync(
        Guid userId,
        string email,
        string username,
        CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;

        var accessTokenExpiresAt = now.AddMinutes(
            _options.AccessTokenMinutes);

        var refreshTokenExpiresAt = now.AddDays(
            _options.RefreshTokenDays);

        // Create JWT claims.
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, userId.ToString()),
            new(JwtRegisteredClaimNames.Email, email),
            new(JwtRegisteredClaimNames.UniqueName, username),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        // Sign the access token.
        var key = new SymmetricSecurityKey(
            Convert.FromBase64String(_options.Secret));

        var credentials = new SigningCredentials(
            key,
            SecurityAlgorithms.HmacSha256);

        var jwt = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            notBefore: now,
            expires: accessTokenExpiresAt,
            signingCredentials: credentials);

        var accessToken = new JwtSecurityTokenHandler()
            .WriteToken(jwt);

        // Generate a cryptographically random refresh token.
        var refreshToken = Convert.ToBase64String(
            RandomNumberGenerator.GetBytes(64));

        var refreshTokenHash = Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes(refreshToken)));

        var refreshTokenEntity = new RefreshToken
        {
            UserId = userId,
            TokenHash = refreshTokenHash,
            CreatedAtUtc = now,
            ExpiresAtUtc = refreshTokenExpiresAt
        };

        _dbContext.RefreshTokens.Add(refreshTokenEntity);

        await _dbContext.SaveChangesAsync(cancellationToken);

        return new AuthTokenResponse
        {
            AccessToken = accessToken,
            RefreshToken = refreshToken,
            AccessTokenExpiresAtUtc = accessTokenExpiresAt,
            RefreshTokenExpiresAtUtc = refreshTokenExpiresAt
        };
    }
}
