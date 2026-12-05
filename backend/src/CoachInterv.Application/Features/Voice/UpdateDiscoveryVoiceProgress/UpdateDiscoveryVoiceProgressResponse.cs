namespace CoachInterv.Application.Features.Voice.UpdateDiscoveryVoiceProgress;

public class UpdateDiscoveryVoiceProgressResponse
{
    public Guid DiscoverySessionId { get; set; }

    public List<string> CompletedFields { get; set; } = [];

    public List<string> MissingFields { get; set; } = [];

    public List<string> NotApplicableFields { get; set; } = [];

    public bool ReadyToComplete { get; set; }
}