
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using CoachInterv.Application.Features.Identity.ResendVerificationCode;
using CoachInterv.Infrastructure.Persistence;
using CoachInterv.Application.Interfaces.Identity;

namespace CoachInterv.Infrastructure.Identity;

public class ResendVerificationCodeService
    : IResendVerificationCodeService
{
    private readonly CoachIntervDbContext _dbContext;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IEmailVerificationService _verificationService;
    private readonly IEmailService _emailService;

    public ResendVerificationCodeService(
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

    public async Task<ResendVerificationCodeResponse> ResendAsync(
        ResendVerificationCodeRequest request,
        CancellationToken cancellationToken = default)
    {
        const string message =
            "If an unverified account exists, a new verification code will be sent.";

        if (string.IsNullOrWhiteSpace(request.Email))
        {
            throw new ArgumentException("Email is required.");
        }

        var user = await _userManager.FindByEmailAsync(
            request.Email.Trim());

        // Do not reveal whether an account exists.
        if (user == null || user.EmailConfirmed || !user.IsActive)
        {
            return new ResendVerificationCodeResponse
            {
                Message = message
            };
        }

        var previousCodes = await _dbContext.EmailVerificationCodes
            .Where(x => x.UserId == user.Id && !x.IsUsed)
            .ToListAsync(cancellationToken);

        var now = DateTime.UtcNow;

        foreach (var previousCode in previousCodes)
        {
            previousCode.IsUsed = true;
            previousCode.UsedAtUtc = now;
        }

        var code = _verificationService.GenerateCode();

        var verificationCode = new Domain.Entities.EmailVerificationCode
        {
            UserId = user.Id,
            CodeHash = _verificationService.HashCode(code),
            CreatedAtUtc = now,
            ExpiresAtUtc = now.AddMinutes(15),
            FailedAttempts = 0,
            IsUsed = false
        };

        _dbContext.EmailVerificationCodes.Add(verificationCode);

        await _dbContext.SaveChangesAsync(cancellationToken);

        await _emailService.SendVerificationCodeAsync(
            user.Email!,
            user.UserName ?? user.Email!,
            code,
            cancellationToken);

        return new ResendVerificationCodeResponse
        {
            Message = message
        };
    }
}
