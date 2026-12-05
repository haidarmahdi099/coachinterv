using CoachInterv.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CoachInterv.Infrastructure.Persistence.Configurations;

public class CandidateProfileConfiguration
    : IEntityTypeConfiguration<CoachInterv.Domain.Entities.CandidateProfile>
{
    public void Configure(EntityTypeBuilder<CoachInterv.Domain.Entities.CandidateProfile> builder)
    {
        builder.ToTable("CandidateProfiles");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.ProfessionalTitle)
            .HasMaxLength(150);

        builder.Property(x => x.CurrentRole)
            .HasMaxLength(150);

        builder.Property(x => x.ProfessionalSummary)
            .HasMaxLength(2000);

        builder.Property(x => x.YearsOfExperience)
            .HasPrecision(4, 1);

        builder.Property(x => x.TargetRole)
            .HasMaxLength(150);

        builder.Property(x => x.CareerGoals)
            .HasMaxLength(2000);

        builder.Property(x => x.IsConfirmed)
            .HasDefaultValue(false);

        builder.Property(x => x.CreatedAtUtc)
            .IsRequired();

        // One candidate profile per user.
        builder.HasOne<ApplicationUser>()
            .WithOne()
            .HasForeignKey<CoachInterv.Domain.Entities.CandidateProfile>(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => x.UserId)
            .IsUnique();
    }
}