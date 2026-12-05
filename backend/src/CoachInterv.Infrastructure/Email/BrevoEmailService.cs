using Microsoft.Extensions.Options;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using CoachInterv.Application.Interfaces.Identity;

namespace CoachInterv.Infrastructure.Email;

public class BrevoEmailService : IEmailService
{
    private readonly HttpClient _httpClient;
    private readonly BrevoOptions _options;

    public BrevoEmailService(
        HttpClient httpClient,
        IOptions<BrevoOptions> options)
    {
        _httpClient = httpClient;
        _options = options.Value;
    }

    public async Task SendVerificationCodeAsync(
        string recipientEmail,
        string recipientName,
        string code,
        CancellationToken cancellationToken = default)
    {
        var request = new BrevoEmailRequest
        {
            Sender = new BrevoSender
            {
                Email = _options.SenderEmail,
                Name = _options.SenderName
            },
            To =
            [
                new BrevoRecipient
                {
                    Email = recipientEmail,
                    Name = recipientName
                }
            ],
            Subject = "Verify your CoachInterv email address",
            HtmlContent = $"""
                <div style="font-family: Arial, sans-serif; max-width: 500px; margin: auto;">
                    <h2>Welcome to CoachInterv!</h2>
                    <p>Use the following code to verify your email address:</p>
                    <h1 style="letter-spacing: 8px;">{code}</h1>
                    <p>This code expires in 15 minutes.</p>
                    <p>If you did not create a CoachInterv account, ignore this email.</p>
                </div>
                """
        };

        using var response = await _httpClient.PostAsJsonAsync(
            "smtp/email",
            request,
            cancellationToken);

        response.EnsureSuccessStatusCode();
    }

    public async Task SendPasswordResetCodeAsync(
    string recipientEmail,
    string recipientName,
    string code,
    CancellationToken cancellationToken = default)
    {
        var request = new BrevoEmailRequest
        {
            Sender = new BrevoSender
            {
                Email = _options.SenderEmail,
                Name = _options.SenderName
            },
            To =
            [
                new BrevoRecipient
            {
                Email = recipientEmail,
                Name = recipientName
            }
            ],
            Subject = "Reset your CoachInterv password",
            HtmlContent = $"""
            <div style="font-family: Arial, sans-serif; max-width: 500px; margin: auto;">
                <h2>Password Reset</h2>
                <p>We received a request to reset your CoachInterv password.</p>
                <p>Use the following code to continue:</p>
                <h1 style="letter-spacing: 8px;">{code}</h1>
                <p>This code expires in 15 minutes.</p>
                <p>If you did not request a password reset, ignore this email.</p>
            </div>
            """
        };

        using var response = await _httpClient.PostAsJsonAsync(
            "smtp/email",
            request,
            cancellationToken);

        response.EnsureSuccessStatusCode();
    }

    private sealed class BrevoEmailRequest
    {
        [JsonPropertyName("sender")]
        public required BrevoSender Sender { get; init; }

        [JsonPropertyName("to")]
        public required List<BrevoRecipient> To { get; init; }

        [JsonPropertyName("subject")]
        public required string Subject { get; init; }

        [JsonPropertyName("htmlContent")]
        public required string HtmlContent { get; init; }
    }

    private sealed class BrevoSender
    {
        [JsonPropertyName("email")]
        public required string Email { get; init; }

        [JsonPropertyName("name")]
        public required string Name { get; init; }
    }

    private sealed class BrevoRecipient
    {
        [JsonPropertyName("email")]
        public required string Email { get; init; }

        [JsonPropertyName("name")]
        public required string Name { get; init; }
    }
}