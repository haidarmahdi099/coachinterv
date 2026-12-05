using System.Text.Json;
using System.Text.Encodings.Web;
using CoachInterv.Infrastructure.AgentCommunication;
using CoachInterv.Infrastructure.LiveKit;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using System.Text;
using CoachInterv.Application.Features.Voice.PersistInterviewVoiceMessage;
using CoachInterv.Application.Features.Voice.UpdateDiscoveryVoiceProgress;
using CoachInterv.Domain.Enums;

namespace CoachInterv.Tests;

public class VoiceContractTests
{
    [Fact]
    public void LiveKitTokenRequestsTheNamedVoiceAgentForTheRoom()
    {
        var token = new LiveKitTokenGenerator(
            Options.Create(new LiveKitOptions
            {
                Url = "wss://livekit.example.test",
                ApiKey = "test-key",
                ApiSecret = "01234567890123456789012345678901"
            }))
            .Generate("discovery-room", "candidate-test");

        var payload = token.Token.Split('.')[1]
            .Replace('-', '+')
            .Replace('_', '/');
        payload = payload.PadRight(payload.Length + (4 - payload.Length % 4) % 4, '=');
        var decodedPayload = Encoding.UTF8.GetString(Convert.FromBase64String(payload));

        Assert.Contains(LiveKitTokenGenerator.AgentName, decodedPayload);
        Assert.Contains("discovery-room", decodedPayload);
    }

    [Fact]
    public void DiscoveryProgressRequiresExactlyEightDisjointFields()
    {
        var request = new UpdateDiscoveryVoiceProgressRequest
        {
            CompletedFields =
            [
                "professional_title", "years_of_experience", "professional_summary",
                "target_role", "career_goals", "skills"
            ],
            MissingFields = [],
            NotApplicableFields = ["current_role", "projects"]
        };

        Assert.Empty(UpdateDiscoveryVoiceProgressRequestValidator.Validate(request));
        request.NotApplicableFields.Remove("projects");
        Assert.NotEmpty(UpdateDiscoveryVoiceProgressRequestValidator.Validate(request));
    }

    [Fact]
    public void InterviewVoiceContractRequiresAssistantTopicAndPreservesNumericEnums()
    {
        var request = new PersistInterviewVoiceMessageRequest
        {
            EventId = "lk-event-1",
            Role = InterviewMessageRole.Assistant,
            Content = "Explain the trade-offs.",
            Action = InterviewMessageAction.Question,
            InterviewPlanTopicId = Guid.NewGuid()
        };

        Assert.Empty(PersistInterviewVoiceMessageRequestValidator.Validate(request));
        Assert.Equal("2", JsonSerializer.Serialize(request.Role));
        Assert.Equal("1", JsonSerializer.Serialize(request.Action));

        request.InterviewPlanTopicId = null;
        Assert.NotEmpty(PersistInterviewVoiceMessageRequestValidator.Validate(request));
    }

    [Fact]
    public void CandidateReplyMayReferenceQuestionButCannotSetAssistantMetadata()
    {
        var request = new PersistInterviewVoiceMessageRequest
        {
            EventId = "lk-event-2",
            Role = InterviewMessageRole.Candidate,
            Content = "A B-tree keeps keys ordered.",
            ReplyToMessageId = Guid.NewGuid()
        };

        Assert.Empty(PersistInterviewVoiceMessageRequestValidator.Validate(request));
        request.Action = InterviewMessageAction.FollowUp;
        Assert.NotEmpty(PersistInterviewVoiceMessageRequestValidator.Validate(request));
    }

    [Fact]
    public async Task VoiceWorkerAuthenticationRejectsMissingAndWrongKeys()
    {
        async Task<AuthenticateResult> Authenticate(string? suppliedKey)
        {
            var handler = new VoiceWorkerApiKeyAuthenticationHandler(
                new TestOptionsMonitor<AuthenticationSchemeOptions>(new()),
                NullLoggerFactory.Instance,
                UrlEncoder.Default,
                Options.Create(new VoiceWorkerOptions { ApiKey = "test-only-key" }));
            var context = new DefaultHttpContext();
            if (suppliedKey is not null)
            {
                context.Request.Headers[VoiceWorkerApiKeyAuthenticationHandler.HeaderName] = suppliedKey;
            }
            await handler.InitializeAsync(
                new AuthenticationScheme(
                    VoiceWorkerApiKeyAuthenticationHandler.SchemeName,
                    null,
                    typeof(VoiceWorkerApiKeyAuthenticationHandler)),
                context);
            return await handler.AuthenticateAsync();
        }

        Assert.True((await Authenticate(null)).None);
        Assert.True((await Authenticate("wrong")).Failure is not null);
        Assert.True((await Authenticate("test-only-key")).Succeeded);
    }

    private sealed class TestOptionsMonitor<T>(T value) : IOptionsMonitor<T>
    {
        public T CurrentValue => value;
        public T Get(string? name) => value;
        public IDisposable? OnChange(Action<T, string?> listener) => null;
    }
}
