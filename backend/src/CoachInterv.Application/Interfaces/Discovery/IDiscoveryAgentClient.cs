
using CoachInterv.Application.Features.Discovery.ExtractProfile;
using CoachInterv.Application.Features.Discovery.SendMessage;

namespace CoachInterv.Application.Interfaces.Discovery;

public interface IDiscoveryAgentClient
{
    Task<DiscoveryAgentResponse> SendMessageAsync(
        DiscoveryAgentRequest request,
        CancellationToken cancellationToken = default);

    Task<CandidateProfileExtractionResponse> ExtractCandidateProfileAsync(
        CandidateProfileExtractionRequest request,
        CancellationToken cancellationToken = default);
}
