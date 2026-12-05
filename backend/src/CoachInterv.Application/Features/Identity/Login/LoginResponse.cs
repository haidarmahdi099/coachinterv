
using CoachInterv.Application.Features.Identity.Tokens;

namespace CoachInterv.Application.Features.Identity.Login;

public class LoginResponse
{
    public string Message { get; set; } = string.Empty;

    public AuthTokenResponse? Tokens { get; set; }
}
