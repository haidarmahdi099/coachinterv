using CoachInterv.Application.Features.Identity.Logout;

namespace CoachInterv.Application.Interfaces.Identity;

public interface ILogoutService
{
    Task LogoutAsync(
        Guid userId,
        LogoutRequest request,
        CancellationToken cancellationToken = default);
}