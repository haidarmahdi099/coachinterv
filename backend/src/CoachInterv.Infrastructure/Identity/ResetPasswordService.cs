
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;
using CoachInterv.Application.Features.Identity.Common;
using CoachInterv.Application.Features.Identity.ResetPassword;
using CoachInterv.Infrastructure.Persistence;
using CoachInterv.Application.Interfaces.Identity;

namespace CoachInterv.Infrastructure.Identity;

public class ResetPasswordService : IResetPasswordService
{
    private readonly CoachIntervDbContext _dbContext;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IEmailVerificationService _verificationService;

    public ResetPasswordService(
        CoachIntervDbContext dbContext,
        UserManager<ApplicationUser> userManager,
        IEmailVerificationService verificationService)
    {
        _dbContext = dbContext;
        _userManager = userManager;
        _verificationService = verificationService;
    }

    public async Task<ResetPasswordResponse> ResetPasswordAsync(
        ResetPasswordRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Email) ||
            string.IsNullOrWhiteSpace(request.Code) ||
            string.IsNullOrWhiteSpace(request.NewPassword))
        {
            throw new ArgumentException("All fields are required.");
        }

        if (request.Code.Length != 6 ||
            !request.Code.All(char.IsDigit))
        {
            throw new ArgumentException("Invalid or expired reset code.");
        }

        var user = await _userManager.FindByEmailAsync(
            request.Email.Trim());

        if (user == null || !user.IsActive || !user.EmailConfirmed)
        {
            throw new ArgumentException("Invalid or expired reset code.");
        }

        var resetCode = await _dbContext.PasswordResetCodes
            .Where(x => x.UserId == user.Id && x.UsedAtUtc == null)
            .OrderByDescending(x => x.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

        if (resetCode == null)
        {
            throw new ArgumentException("Invalid or expired reset code.");
        }

        var now = DateTime.UtcNow;

        if (resetCode.ExpiresAtUtc <= now)
        {
            resetCode.UsedAtUtc = now;
            await _dbContext.SaveChangesAsync(cancellationToken);

            throw new ArgumentException("Invalid or expired reset code.");
        }

        if (resetCode.FailedAttempts >= 5)
        {
            resetCode.UsedAtUtc = now;
            await _dbContext.SaveChangesAsync(cancellationToken);

            throw new ArgumentException("Invalid or expired reset code.");
        }

        var suppliedHash = _verificationService.HashCode(request.Code);

        var suppliedBytes = Encoding.UTF8.GetBytes(suppliedHash);
        var storedBytes = Encoding.UTF8.GetBytes(resetCode.CodeHash);

        var codeMatches =
            suppliedBytes.Length == storedBytes.Length &&
            CryptographicOperations.FixedTimeEquals(
                suppliedBytes,
                storedBytes);

        if (!codeMatches)
        {
            resetCode.FailedAttempts++;

            if (resetCode.FailedAttempts >= 5)
            {
                resetCode.UsedAtUtc = now;
            }

            await _dbContext.SaveChangesAsync(cancellationToken);

            throw new ArgumentException("Invalid or expired reset code.");
        }

        // Apply the same minimum length as registration.
        var passwordErrors = PasswordPolicy.Validate(request.NewPassword);

        if (passwordErrors.Count > 0)
        {
            throw new ArgumentException(
                string.Join(" ", passwordErrors));
        }

        // Validate using ASP.NET Core Identity rules.
        foreach (var validator in _userManager.PasswordValidators)
        {
            var validationResult = await validator.ValidateAsync(
                _userManager,
                user,
                request.NewPassword);

            if (!validationResult.Succeeded)
            {
                var errors = string.Join(
                    " ",
                    validationResult.Errors.Select(x => x.Description));

                throw new ArgumentException(errors);
            }
        }

        // Update the password and revoke refresh tokens atomically.
        await using var transaction =
            await _dbContext.Database.BeginTransactionAsync(
                cancellationToken);

        resetCode.UsedAtUtc = now;

        user.PasswordHash = _userManager.PasswordHasher.HashPassword(
            user,
            request.NewPassword);

        // Invalidates existing security-stamp-based sessions and tokens.
        user.SecurityStamp = Guid.NewGuid().ToString();

        var updateResult = await _userManager.UpdateAsync(user);

        if (!updateResult.Succeeded)
        {
            var errors = string.Join(
                " ",
                updateResult.Errors.Select(x => x.Description));

            throw new InvalidOperationException(
                $"Password update failed: {errors}");
        }

        var activeRefreshTokens = await _dbContext.RefreshTokens
            .Where(x => x.UserId == user.Id &&
                        x.RevokedAtUtc == null)
            .ToListAsync(cancellationToken);

        foreach (var token in activeRefreshTokens)
        {
            token.RevokedAtUtc = now;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return new ResetPasswordResponse
        {
            Message = "Your password has been reset successfully."
        };
    }
}
