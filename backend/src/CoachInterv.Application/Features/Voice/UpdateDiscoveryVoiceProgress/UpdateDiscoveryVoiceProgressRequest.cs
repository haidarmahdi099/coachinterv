namespace CoachInterv.Application.Features.Voice.UpdateDiscoveryVoiceProgress;

public class UpdateDiscoveryVoiceProgressRequest
{
    public List<string> CompletedFields { get; set; } = [];

    public List<string> MissingFields { get; set; } = [];

    public List<string> NotApplicableFields { get; set; } = [];
}