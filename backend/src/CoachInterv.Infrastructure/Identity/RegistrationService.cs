
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using CoachInterv.Application.Features.Identity.Register;
using CoachInterv.Infrastructure.Persistence;
using CoachInterv.Application.Interfaces.Identity;

namespace CoachInterv.Infrastructure.Identity;

public class RegistrationService : IRegistrationService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly CoachIntervDbContext _dbContext;
    private readonly IEmailVerificationService _verificationService;
    private readonly IEmailService _emailService;

    public RegistrationService(
        UserManager<ApplicationUser> userManager,
        CoachIntervDbContext dbContext,
        IEmailVerificationService verificationService,
        IEmailService emailService)
    {
        _userManager = userManager;
        _dbContext = dbContext;
        _verificationService = verificationService;
        _emailService = emailService;
    }

    public async Task<RegisterResponse> RegisterAsync(
        RegisterRequest request,
        CancellationToken cancellationToken = default)
    {
        // 1. Validate the registration request.
        var validationErrors = RegisterRequestValidator.Validate(request);

        if (validationErrors.Count > 0)
        {
            throw new ArgumentException(
                string.Join(" ", validationErrors));
        }

        var username = request.Username.Trim();
        var email = request.Email.Trim();

        // 2. Check whether the username or email already exists.
        if (await _userManager.FindByNameAsync(username) is not null)
        {
            throw new InvalidOperationException(
                "This username is already registered.");
        }

        if (await _userManager.FindByEmailAsync(email) is not null)
        {
            throw new InvalidOperationException(
                "This email address is already registered.");
        }

        // 3. Create the user as an unverified account.
        var user = new ApplicationUser
        {
            UserName = username,
            Email = email,
            EmailConfirmed = false,
            IsActive = true
        };

        var identityResult = await _userManager.CreateAsync(
            user,
            request.Password);

        if (!identityResult.Succeeded)
        {
            var errors = string.Join(
                "; ",
                identityResult.Errors.Select(error => error.Description));

            throw new InvalidOperationException(errors);
        }

        // 4. Generate the verification code.
        var code = _verificationService.GenerateCode();

        var codeHash = _verificationService.HashCode(code);

        var now = DateTime.UtcNow;

        // 5. Invalidate any previous unused codes for this user.
        var previousCodes = await _dbContext.EmailVerificationCodes
            .Where(x => x.UserId == user.Id && !x.IsUsed)
            .ToListAsync(cancellationToken);

        foreach (var previousCode in previousCodes)
        {
            previousCode.IsUsed = true;
            previousCode.UsedAtUtc = now;
        }

        // 6. Store the hashed code with a 15-minute expiration.
        var verificationCode = new Domain.Entities.EmailVerificationCode
        {
            UserId = user.Id,
            CodeHash = codeHash,
            CreatedAtUtc = now,
            ExpiresAtUtc = now.AddMinutes(15),
            FailedAttempts = 0,
            IsUsed = false
        };

        _dbContext.EmailVerificationCodes.Add(verificationCode);

        await _dbContext.SaveChangesAsync(cancellationToken);

        // 7. Send the original code through Brevo.
        // The database record is already saved, so a failed email
        // delivery can be handled by a future resend endpoint.
        await _emailService.SendVerificationCodeAsync(
            email,
            username,
            code,
            cancellationToken);

        return new RegisterResponse
        {
            Message = "Registration successful. Please check your email for the verification code."
        };
    }
}
