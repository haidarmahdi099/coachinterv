using CoachInterv.Application.Features.Interviews.GenerateInterviewPlan;
using CoachInterv.Application.Interfaces.Interviews;
using Microsoft.Extensions.Options;
using System.Net.Http.Json;

namespace CoachInterv.Infrastructure.AgentCommunication;

public class InterviewPlanAgentClient : IInterviewPlanAgentClient
{
    private readonly HttpClient _httpClient;
    private readonly AgentOptions _agentOptions;

    public InterviewPlanAgentClient(
        HttpClient httpClient,
        IOptions<AgentOptions> agentOptions)
    {
        _httpClient = httpClient;
        _agentOptions = agentOptions.Value;
    }

    public async Task<InterviewPlanGenerationAgentResponse> GenerateAsync(
        InterviewPlanGenerationAgentRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(_agentOptions.ApiKey))
        {
            throw new InvalidOperationException(
                "The Interview Plan Agent API key is not configured.");
        }

        using var httpRequest = new HttpRequestMessage(
            HttpMethod.Post,
            "api/interview-plans/generate");

        httpRequest.Headers.TryAddWithoutValidation(
            "X-Agent-Api-Key",
            _agentOptions.ApiKey);

        httpRequest.Content = JsonContent.Create(request);

        using var response = await _httpClient.SendAsync(
            httpRequest,
            cancellationToken);

        response.EnsureSuccessStatusCode();

        var agentResponse =
            await response.Content.ReadFromJsonAsync<InterviewPlanGenerationAgentResponse>(
                cancellationToken: cancellationToken);

        return agentResponse
            ?? throw new InvalidOperationException(
                "The Interview Plan Agent returned an empty response.");
    }
}