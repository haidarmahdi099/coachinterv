
using CoachInterv.Application.Features.Discovery.SendMessage;

namespace CoachInterv.Application.Features.Discovery.ExtractProfile;

public class CandidateProfileExtractionRequest
{
    public Guid DiscoverySessionId { get; set; }

    public List<DiscoveryAgentMessage> Conversation { get; set; } = [];
}
