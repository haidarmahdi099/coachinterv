using CoachInterv.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CoachInterv.Infrastructure.Persistence.Configurations;

public class CandidateProjectConfiguration
    : IEntityTypeConfiguration<CandidateProject>
{
    public void Configure(EntityTypeBuilder<CandidateProject> builder)
    {
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Name)
            .HasMaxLength(150);

        builder.Property(x => x.Description)
            .HasMaxLength(2000);

        builder.Property(x => x.Technologies)
            .HasColumnType("jsonb");

        builder.HasOne(x => x.CandidateProfile)
            .WithMany(x => x.Projects)
            .HasForeignKey(x => x.CandidateProfileId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => x.CandidateProfileId);
    }
}