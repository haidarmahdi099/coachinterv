using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;

namespace CoachInterv.Infrastructure.AgentCommunication;

public class VoiceWorkerApiKeyAuthenticationHandler
    : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string SchemeName = "VoiceWorkerApiKey";
    public const string HeaderName = "X-Voice-Worker-Api-Key";

    private readonly VoiceWorkerOptions _voiceWorkerOptions;

    public VoiceWorkerApiKeyAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        IOptions<VoiceWorkerOptions> voiceWorkerOptions)
        : base(options, logger, encoder)
    {
        _voiceWorkerOptions = voiceWorkerOptions.Value;
    }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue(HeaderName, out var providedKey))
        {
            return Task.FromResult(
                AuthenticateResult.NoResult());
        }

        var configuredKey = _voiceWorkerOptions.ApiKey;

        if (string.IsNullOrWhiteSpace(configuredKey))
        {
            return Task.FromResult(
                AuthenticateResult.Fail(
                    "Voice Worker API key is not configured."));
        }

        var providedBytes = Encoding.UTF8.GetBytes(providedKey.ToString());
        var configuredBytes = Encoding.UTF8.GetBytes(configuredKey);

        if (!CryptographicOperations.FixedTimeEquals(
                providedBytes,
                configuredBytes))
        {
            return Task.FromResult(
                AuthenticateResult.Fail("Invalid Voice Worker API key."));
        }

        var claims = new[]
        {
            new Claim(ClaimTypes.Name, "CoachIntervVoiceWorker"),
            new Claim(ClaimTypes.Role, "VoiceWorker")
        };

        var identity = new ClaimsIdentity(claims, SchemeName);
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, SchemeName);

        return Task.FromResult(
            AuthenticateResult.Success(ticket));
    }
}