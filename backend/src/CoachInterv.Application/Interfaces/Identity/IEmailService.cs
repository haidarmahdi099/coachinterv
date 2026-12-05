namespace CoachInterv.Application.Interfaces.Identity;

public interface IEmailService
{
    Task SendVerificationCodeAsync(
        string recipientEmail,
        string recipientName,
        string code,
        CancellationToken cancellationToken = default);

    Task SendPasswordResetCodeAsync(
string recipientEmail,
string recipientName,
string code,
CancellationToken cancellationToken = default);
}