
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using CoachInterv.Application.Features.Identity.VerifyEmail;
using CoachInterv.Infrastructure.Persistence;
using CoachInterv.Application.Interfaces.Identity;

namespace CoachInterv.Infrastructure.Identity;

public class EmailConfirmationService : IEmailConfirmationService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly CoachIntervDbContext _dbContext;
    private readonly IEmailVerificationService _verificationService;

    public EmailConfirmationService(
        UserManager<ApplicationUser> userManager,
        CoachIntervDbContext dbContext,
        IEmailVerificationService verificationService)
    {
        _userManager = userManager;
        _dbContext = dbContext;
        _verificationService = verificationService;
    }

    public async Task<VerifyEmailResponse> VerifyAsync(
        VerifyEmailRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Email) ||
            string.IsNullOrWhiteSpace(request.Code) ||
            request.Code.Length != 6 ||
            !request.Code.All(char.IsDigit))
        {
            throw new ArgumentException(
                "A valid email address and six-digit code are required.");
        }

        var user = await _userManager.FindByEmailAsync(
            request.Email.Trim());

        if (user is null)
        {
            throw new InvalidOperationException(
                "Invalid email address or verification code.");
        }

        if (user.EmailConfirmed)
        {
            return new VerifyEmailResponse
            {
                Message = "Email address is already verified."
            };
        }

        var verification = await _dbContext.EmailVerificationCodes
            .Where(x => x.UserId == user.Id && !x.IsUsed)
            .OrderByDescending(x => x.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

        if (verification is null)
        {
            throw new InvalidOperationException(
                "No active verification code was found.");
        }

        var now = DateTime.UtcNow;

        if (verification.ExpiresAtUtc <= now)
        {
            verification.IsUsed = true;
            verification.UsedAtUtc = now;

            await _dbContext.SaveChangesAsync(cancellationToken);

            throw new InvalidOperationException(
                "Verification code has expired. Request a new code.");
        }

        if (verification.FailedAttempts >= 5)
        {
            throw new InvalidOperationException(
                "Too many incorrect attempts. Request a new code.");
        }

        var submittedHash = _verificationService.HashCode(request.Code);

        var expectedBytes = Convert.FromHexString(verification.CodeHash);
        var submittedBytes = Convert.FromHexString(submittedHash);

        if (!CryptographicOperations.FixedTimeEquals(
            expectedBytes,
            submittedBytes))
        {
            verification.FailedAttempts++;

            await _dbContext.SaveChangesAsync(cancellationToken);

            throw new InvalidOperationException(
                "Invalid email address or verification code.");
        }

        user.EmailConfirmed = true;

        var result = await _userManager.UpdateAsync(user);

        if (!result.Succeeded)
        {
            var errors = string.Join(
                "; ",
                result.Errors.Select(error => error.Description));

            throw new InvalidOperationException(
                $"Unable to confirm email address: {errors}");
        }

        verification.IsUsed = true;
        verification.UsedAtUtc = now;

        await _dbContext.SaveChangesAsync(cancellationToken);

        return new VerifyEmailResponse
        {
            Message = "Email verified successfully. Your account is now active."
        };
    }
}
