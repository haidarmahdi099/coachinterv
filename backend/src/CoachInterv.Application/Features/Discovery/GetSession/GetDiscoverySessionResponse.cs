namespace CoachInterv.Application.Features.Discovery.GetSession;

public class GetDiscoverySessionResponse
{
    public Guid Id { get; set; }

    public string Status { get; set; } = string.Empty;

    public DateTime? StartedAtUtc { get; set; }

    public DateTime? CompletedAtUtc { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public DateTime? UpdatedAtUtc { get; set; }
}