namespace CoachInterv.Application.Interfaces.Identity;

public interface IEmailVerificationService
{
    string GenerateCode();

    string HashCode(string code);
}
