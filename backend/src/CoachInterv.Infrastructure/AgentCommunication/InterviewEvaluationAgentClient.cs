using CoachInterv.Application.Features.Evaluation.GenerateInterviewEvaluation;
using CoachInterv.Application.Interfaces.Evaluation;
using Microsoft.Extensions.Options;
using System.Net.Http.Json;

namespace CoachInterv.Infrastructure.AgentCommunication;

public class InterviewEvaluationAgentClient
    : IInterviewEvaluationAgentClient
{
    private readonly HttpClient _httpClient;
    private readonly AgentOptions _agentOptions;

    public InterviewEvaluationAgentClient(
        HttpClient httpClient,
        IOptions<AgentOptions> agentOptions)
    {
        _httpClient = httpClient;
        _agentOptions = agentOptions.Value;
    }

    public async Task<GenerateInterviewEvaluationResponse> GenerateAsync(
        GenerateInterviewEvaluationRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(_agentOptions.ApiKey))
        {
            throw new InvalidOperationException(
                "The Interview Evaluation Agent API key is not configured.");
        }

        using var httpRequest = new HttpRequestMessage(
            HttpMethod.Post,
            "api/interview-evaluations/generate");

        httpRequest.Headers.TryAddWithoutValidation(
            "X-Agent-Api-Key",
            _agentOptions.ApiKey);

        httpRequest.Content = JsonContent.Create(request);

        using var response = await _httpClient.SendAsync(
            httpRequest,
            cancellationToken);

        response.EnsureSuccessStatusCode();

        var agentResponse =
            await response.Content.ReadFromJsonAsync<
                GenerateInterviewEvaluationResponse>(
                cancellationToken: cancellationToken);

        return agentResponse
            ?? throw new InvalidOperationException(
                "The Interview Evaluation Agent returned an empty response.");
    }
}