
using CoachInterv.Application.Features.Identity.ForgotPassword;
using CoachInterv.Application.Features.Identity.Login;
using CoachInterv.Application.Features.Identity.Logout;
using CoachInterv.Application.Features.Identity.Register;
using CoachInterv.Application.Features.Identity.ResendPasswordResetCode;
using CoachInterv.Application.Features.Identity.ResendVerificationCode;
using CoachInterv.Application.Features.Identity.ResetPassword;
using CoachInterv.Application.Features.Identity.Tokens;
using CoachInterv.Application.Features.Identity.VerifyEmail;
using CoachInterv.Application.Interfaces.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace CoachInterv.API.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly IRegistrationService _registrationService;
    private readonly IEmailConfirmationService _emailConfirmationService;
    private readonly ILoginService _loginService;
    private readonly IRefreshTokenService _refreshTokenService;
    private readonly ILogoutService _logoutService;
    private readonly IForgotPasswordService _forgotPasswordService;
    private readonly IResetPasswordService _resetPasswordService;
    private readonly IResendVerificationCodeService _resendVerificationCodeService;
    private readonly IResendPasswordResetCodeService _resendPasswordResetCodeService;

    public AuthController(
        IRegistrationService registrationService,
        IEmailConfirmationService emailConfirmationService,
        ILoginService loginService,
        IRefreshTokenService refreshTokenService,
        ILogoutService logoutService,
        IForgotPasswordService forgotPasswordService,
        IResetPasswordService resetPasswordService,
        IResendVerificationCodeService resendVerificationCodeService,
        IResendPasswordResetCodeService resendPasswordResetCodeService)
    {
        _registrationService = registrationService;
        _emailConfirmationService = emailConfirmationService;
        _loginService = loginService;
        _refreshTokenService = refreshTokenService;
        _logoutService = logoutService;
        _forgotPasswordService = forgotPasswordService;
        _resetPasswordService = resetPasswordService;
        _resendVerificationCodeService = resendVerificationCodeService;
        _resendPasswordResetCodeService = resendPasswordResetCodeService;
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register(
        [FromBody] RegisterRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var response = await _registrationService.RegisterAsync(
                request, cancellationToken);

            return Ok(response);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [HttpPost("verify-email")]
    public async Task<IActionResult> VerifyEmail(
        [FromBody] VerifyEmailRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var response = await _emailConfirmationService.VerifyAsync(
                request, cancellationToken);

            return Ok(response);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(
        [FromBody] LoginRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var response = await _loginService.LoginAsync(
                request, cancellationToken);

            return Ok(response);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new { message = ex.Message });
        }
    }

    [HttpPost("refresh-token")]
    public async Task<IActionResult> RefreshToken(
        [FromBody] RefreshTokenRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var response = await _refreshTokenService.RefreshAsync(
                request, cancellationToken);

            return Ok(response);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new { message = ex.Message });
        }
    }

    [AllowAnonymous]
    [HttpPost("forgot-password")]
    public async Task<IActionResult> ForgotPassword(
        [FromBody] ForgotPasswordRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var response = await _forgotPasswordService.ForgotPasswordAsync(
                request, cancellationToken);

            return Ok(response);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [AllowAnonymous]
    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword(
        [FromBody] ResetPasswordRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var response = await _resetPasswordService.ResetPasswordAsync(
                request, cancellationToken);

            return Ok(response);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [Authorize]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout(
        [FromBody] LogoutRequest request,
        CancellationToken cancellationToken)
    {
        var userIdValue =
            User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value
            ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (!Guid.TryParse(userIdValue, out var userId))
        {
            return Unauthorized(new { message = "Invalid access token." });
        }

        await _logoutService.LogoutAsync(
            userId, request, cancellationToken);

        return Ok(new { message = "Logged out successfully." });
    }

    [AllowAnonymous]
    [HttpPost("resend-verification-code")]
    public async Task<IActionResult> ResendVerificationCode(
    [FromBody] ResendVerificationCodeRequest request,
    CancellationToken cancellationToken)
    {
        try
        {
            var response = await _resendVerificationCodeService.ResendAsync(
                request,
                cancellationToken);

            return Ok(response);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [AllowAnonymous]
    [HttpPost("resend-password-reset-code")]
    public async Task<IActionResult> ResendPasswordResetCode(
    [FromBody] ResendPasswordResetCodeRequest request,
    CancellationToken cancellationToken)
    {
        try
        {
            var response = await _resendPasswordResetCodeService.ResendAsync(
                request,
                cancellationToken);

            return Ok(response);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}
