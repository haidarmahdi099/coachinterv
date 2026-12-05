
using CoachInterv.Application.Features.Discovery.ExtractProfile;
using CoachInterv.Application.Features.Discovery.SendMessage;
using CoachInterv.Application.Interfaces.Discovery;
using Microsoft.Extensions.Options;
using System.Net.Http.Json;

namespace CoachInterv.Infrastructure.AgentCommunication;

public class DiscoveryAgentClient : IDiscoveryAgentClient
{
    private readonly HttpClient _httpClient;
    private readonly AgentOptions _agentOptions;

    public DiscoveryAgentClient(
        HttpClient httpClient,
        IOptions<AgentOptions> agentOptions)
    {
        _httpClient = httpClient;
        _agentOptions = agentOptions.Value;
    }

    public async Task<DiscoveryAgentResponse> SendMessageAsync(
        DiscoveryAgentRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(_agentOptions.ApiKey))
        {
            throw new InvalidOperationException(
                "The Discovery Agent API key is not configured.");
        }

        using var httpRequest = new HttpRequestMessage(
            HttpMethod.Post,
            "api/discovery/message");

        httpRequest.Headers.TryAddWithoutValidation(
            "X-Agent-Api-Key",
            _agentOptions.ApiKey);

        httpRequest.Content = JsonContent.Create(request);

        using var response = await _httpClient.SendAsync(
            httpRequest,
            cancellationToken);

        response.EnsureSuccessStatusCode();

        var agentResponse =
            await response.Content.ReadFromJsonAsync<DiscoveryAgentResponse>(
                cancellationToken: cancellationToken);

        return agentResponse
            ?? throw new InvalidOperationException(
                "The Discovery Agent returned an empty response.");
    }

    public async Task<CandidateProfileExtractionResponse>
        ExtractCandidateProfileAsync(
            CandidateProfileExtractionRequest request,
            CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(_agentOptions.ApiKey))
        {
            throw new InvalidOperationException(
                "The Discovery Agent API key is not configured.");
        }

        using var httpRequest = new HttpRequestMessage(
            HttpMethod.Post,
            "api/discovery/extract-profile");

        httpRequest.Headers.TryAddWithoutValidation(
            "X-Agent-Api-Key",
            _agentOptions.ApiKey);

        httpRequest.Content = JsonContent.Create(request);

        using var response = await _httpClient.SendAsync(
            httpRequest,
            cancellationToken);

        response.EnsureSuccessStatusCode();

        var extractionResponse =
            await response.Content.ReadFromJsonAsync<CandidateProfileExtractionResponse>(
                cancellationToken: cancellationToken);

        return extractionResponse
            ?? throw new InvalidOperationException(
                "The Discovery Agent returned an empty candidate profile.");
    }
}
