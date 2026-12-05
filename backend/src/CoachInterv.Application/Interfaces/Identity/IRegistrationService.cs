using CoachInterv.Application.Features.Identity.Register;

namespace CoachInterv.Application.Interfaces.Identity;

public interface IRegistrationService
{
    Task<RegisterResponse> RegisterAsync(
        RegisterRequest request,
        CancellationToken cancellationToken = default);
}
