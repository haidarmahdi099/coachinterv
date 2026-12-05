using CoachInterv.Application.Features.Sessions.SendInterviewMessage;
using CoachInterv.Application.Interfaces.Sessions;
using Microsoft.Extensions.Options;
using System.Net.Http.Json;

namespace CoachInterv.Infrastructure.AgentCommunication;

public class InterviewAgentClient : IInterviewAgentClient
{
    private readonly HttpClient _httpClient;
    private readonly AgentOptions _agentOptions;

    public InterviewAgentClient(
        HttpClient httpClient,
        IOptions<AgentOptions> agentOptions)
    {
        _httpClient = httpClient;
        _agentOptions = agentOptions.Value;
    }

    public async Task<InterviewAgentResponse> GenerateResponseAsync(
        InterviewAgentRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(_agentOptions.ApiKey))
        {
            throw new InvalidOperationException(
                "The Interview Agent API key is not configured.");
        }

        using var httpRequest = new HttpRequestMessage(
            HttpMethod.Post,
            "api/interviews/respond");

        httpRequest.Headers.TryAddWithoutValidation(
            "X-Agent-Api-Key",
            _agentOptions.ApiKey);

        httpRequest.Content = JsonContent.Create(request);

        using var response = await _httpClient.SendAsync(
            httpRequest,
            cancellationToken);

        response.EnsureSuccessStatusCode();

        var agentResponse =
            await response.Content.ReadFromJsonAsync<InterviewAgentResponse>(
                cancellationToken: cancellationToken);

        return agentResponse
            ?? throw new InvalidOperationException(
                "The Interview Agent returned an empty response.");
    }
}