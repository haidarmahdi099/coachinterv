namespace CoachInterv.Infrastructure.Discovery;

public class DiscoveryProfileIncompleteException : InvalidOperationException
{
    public IReadOnlyList<string> MissingFields { get; }

    public DiscoveryProfileIncompleteException(
        IEnumerable<string> missingFields)
        : base(
            "The candidate profile is incomplete. Missing information: " +
            string.Join(", ", missingFields))
    {
        MissingFields = missingFields.ToList();
    }
}