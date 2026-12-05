using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using CoachInterv.Application.Features.Identity.ForgotPassword;
using CoachInterv.Domain.Entities;
using CoachInterv.Infrastructure.Persistence;
using CoachInterv.Application.Interfaces.Identity;

namespace CoachInterv.Infrastructure.Identity;

public class ForgotPasswordService : IForgotPasswordService
{
    private readonly CoachIntervDbContext _dbContext;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IEmailVerificationService _verificationService;
    private readonly IEmailService _emailService;

    public ForgotPasswordService(
        CoachIntervDbContext dbContext,
        UserManager<ApplicationUser> userManager,
        IEmailVerificationService verificationService,
        IEmailService emailService)
    {
        _dbContext = dbContext;
        _userManager = userManager;
        _verificationService = verificationService;
        _emailService = emailService;
    }

    public async Task<ForgotPasswordResponse> ForgotPasswordAsync(
        ForgotPasswordRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Email))
        {
            throw new ArgumentException("Email is required.");
        }

        var email = request.Email.Trim();

        var user = await _userManager.FindByEmailAsync(email);

        // Return the same response whether the account exists or not.
        // This prevents email address enumeration.
        if (user == null || !user.IsActive || !user.EmailConfirmed)
        {
            return new ForgotPasswordResponse
            {
                Message = "If an eligible account exists, a password reset code will be sent."
            };
        }

        var previousCodes = await _dbContext.PasswordResetCodes
            .Where(x => x.UserId == user.Id && x.UsedAtUtc == null)
            .ToListAsync(cancellationToken);

        foreach (var previousCode in previousCodes)
        {
            previousCode.UsedAtUtc = DateTime.UtcNow;
        }

        var code = _verificationService.GenerateCode();

        var resetCode = new PasswordResetCode
        {
            UserId = user.Id,
            CodeHash = _verificationService.HashCode(code),
            CreatedAtUtc = DateTime.UtcNow,
            ExpiresAtUtc = DateTime.UtcNow.AddMinutes(15),
            FailedAttempts = 0
        };

        _dbContext.PasswordResetCodes.Add(resetCode);

        await _dbContext.SaveChangesAsync(cancellationToken);

        await _emailService.SendPasswordResetCodeAsync(
            user.Email!,
            user.UserName ?? user.Email!,
            code,
            cancellationToken);

        return new ForgotPasswordResponse
        {
            Message = "If an eligible account exists, a password reset code will be sent."
        };
    }
}