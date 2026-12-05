using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using CoachInterv.Application.Features.Identity.ResendPasswordResetCode;
using CoachInterv.Domain.Entities;
using CoachInterv.Infrastructure.Persistence;
using CoachInterv.Application.Interfaces.Identity;

namespace CoachInterv.Infrastructure.Identity;

public class ResendPasswordResetCodeService
    : IResendPasswordResetCodeService
{
    private readonly CoachIntervDbContext _dbContext;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IEmailVerificationService _verificationService;
    private readonly IEmailService _emailService;

    public ResendPasswordResetCodeService(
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

    public async Task<ResendPasswordResetCodeResponse> ResendAsync(
        ResendPasswordResetCodeRequest request,
        CancellationToken cancellationToken = default)
    {
        const string message =
            "If an eligible account exists, a new password reset code will be sent.";

        if (string.IsNullOrWhiteSpace(request.Email))
        {
            throw new ArgumentException("Email is required.");
        }

        var user = await _userManager.FindByEmailAsync(
            request.Email.Trim());

        // Do not reveal whether an account exists.
        if (user == null || !user.IsActive || !user.EmailConfirmed)
        {
            return new ResendPasswordResetCodeResponse
            {
                Message = message
            };
        }

        var previousCodes = await _dbContext.PasswordResetCodes
    .Where(x => x.UserId == user.Id && x.UsedAtUtc == null)
    .ToListAsync(cancellationToken);

        var now = DateTime.UtcNow;

        foreach (var previousCode in previousCodes)
        {
            previousCode.UsedAtUtc = now;
        }

        var code = _verificationService.GenerateCode();

        var resetCode = new PasswordResetCode
        {
            UserId = user.Id,
            CodeHash = _verificationService.HashCode(code),
            CreatedAtUtc = now,
            ExpiresAtUtc = now.AddMinutes(15),
            FailedAttempts = 0
        };

        _dbContext.PasswordResetCodes.Add(resetCode);

        await _dbContext.SaveChangesAsync(cancellationToken);

        await _emailService.SendPasswordResetCodeAsync(
            user.Email!,
            user.UserName ?? user.Email!,
            code,
            cancellationToken);

        return new ResendPasswordResetCodeResponse
        {
            Message = message
        };
    }
}