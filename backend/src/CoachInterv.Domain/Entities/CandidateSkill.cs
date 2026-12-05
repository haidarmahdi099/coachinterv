namespace CoachInterv.Domain.Entities;

public class CandidateSkill
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid CandidateProfileId { get; set; }

    public string Name { get; set; } = string.Empty;

    public CandidateProfile CandidateProfile { get; set; }
        = null!;
}