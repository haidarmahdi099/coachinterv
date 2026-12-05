namespace CoachInterv.Domain.Entities;

public class CandidateProject
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid CandidateProfileId { get; set; }

    public string? Name { get; set; }

    public string? Description { get; set; }

    public ICollection<string> Technologies { get; set; }
        = new List<string>();

    public CandidateProfile CandidateProfile { get; set; }
        = null!;
}