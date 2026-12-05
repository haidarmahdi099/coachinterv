namespace CoachInterv.Application.Features.Identity.Logout;

public class LogoutRequest
{
    public string RefreshToken { get; set; } = string.Empty;
}