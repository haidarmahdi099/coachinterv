
using Microsoft.Extensions.Configuration;
using System.Security.Cryptography;
using System.Text;
using CoachInterv.Application.Interfaces.Identity;

namespace CoachInterv.Infrastructure.Authentication;

public class EmailVerificationService : IEmailVerificationService
{
    private readonly byte[] _secretKey;

    public EmailVerificationService(IConfiguration configuration)
    {
        var key = configuration["EMAIL_VERIFICATION_HMAC_KEY"];

        if (string.IsNullOrWhiteSpace(key))
        {
            throw new InvalidOperationException(
                "EMAIL_VERIFICATION_HMAC_KEY is missing.");
        }

        try
        {
            _secretKey = Convert.FromBase64String(key);
        }
        catch (FormatException)
        {
            throw new InvalidOperationException(
                "EMAIL_VERIFICATION_HMAC_KEY must be valid Base64.");
        }

        if (_secretKey.Length < 32)
        {
            throw new InvalidOperationException(
                "EMAIL_VERIFICATION_HMAC_KEY must contain at least 32 bytes.");
        }
    }

    public string GenerateCode()
    {
        return RandomNumberGenerator
            .GetInt32(0, 1_000_000)
            .ToString("D6");
    }

    public string HashCode(string code)
    {
        using var hmac = new HMACSHA256(_secretKey);

        var hash = hmac.ComputeHash(
            Encoding.UTF8.GetBytes(code));

        return Convert.ToHexString(hash);
    }
}
