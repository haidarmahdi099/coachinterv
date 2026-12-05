using CoachInterv.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CoachInterv.Infrastructure.Persistence.Configurations;

public class DiscoveryMessageConfiguration
    : IEntityTypeConfiguration<DiscoveryMessage>
{
    public void Configure(EntityTypeBuilder<DiscoveryMessage> builder)
    {
        builder.ToTable("DiscoveryMessages");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Role)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(x => x.Content)
            .HasColumnType("text")
            .IsRequired();

        builder.Property(x => x.VoiceEventId)
    .HasMaxLength(150);

        builder.HasIndex(x => new
        {
            x.DiscoverySessionId,
            x.VoiceEventId
        })
        .IsUnique();
        builder.Property(x => x.CreatedAtUtc)
            .IsRequired();

        builder.HasOne<DiscoverySession>()
            .WithMany()
            .HasForeignKey(x => x.DiscoverySessionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => new
        {
            x.DiscoverySessionId,
            x.CreatedAtUtc
        });
    }
}