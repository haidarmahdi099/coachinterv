using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;

namespace CoachInterv.Infrastructure.AgentCommunication;

public class AgentApiKeyAuthenticationHandler
    : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string SchemeName = "AgentApiKey";
    public const string HeaderName = "X-Agent-Api-Key";

    private readonly AgentOptions _agentOptions;

    public AgentApiKeyAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        IOptions<AgentOptions> agentOptions)
        : base(options, logger, encoder)
    {
        _agentOptions = agentOptions.Value;
    }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue(HeaderName, out var providedKey))
        {
            return Task.FromResult(
                AuthenticateResult.NoResult());
        }

        var configuredKey = _agentOptions.ApiKey;

        if (string.IsNullOrWhiteSpace(configuredKey))
        {
            return Task.FromResult(
                AuthenticateResult.Fail("Agent API key is not configured."));
        }

        var providedBytes = Encoding.UTF8.GetBytes(providedKey.ToString());
        var configuredBytes = Encoding.UTF8.GetBytes(configuredKey);

        if (!CryptographicOperations.FixedTimeEquals(
                providedBytes,
                configuredBytes))
        {
            return Task.FromResult(
                AuthenticateResult.Fail("Invalid agent API key."));
        }

        var claims = new[]
        {
            new Claim(ClaimTypes.Name, "DiscoveryAgent"),
            new Claim(ClaimTypes.Role, "Agent")
        };

        var identity = new ClaimsIdentity(claims, SchemeName);
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, SchemeName);

        return Task.FromResult(
            AuthenticateResult.Success(ticket));
    }
}