namespace CoachInterv.Application.Features.Discovery.GetHistory;

public class GetDiscoveryHistoryItemResponse
{
    public Guid Id { get; set; }

    public string Status { get; set; } = string.Empty;

    public DateTime CreatedAtUtc { get; set; }

    public DateTime? StartedAtUtc { get; set; }

    public DateTime? CompletedAtUtc { get; set; }
}