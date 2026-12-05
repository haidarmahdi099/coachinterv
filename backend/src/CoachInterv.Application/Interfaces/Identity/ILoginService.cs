using CoachInterv.Application.Features.Identity.Login;

namespace CoachInterv.Application.Interfaces.Identity;

public interface ILoginService
{
    Task<LoginResponse> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken = default);
}
