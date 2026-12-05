using CoachInterv.Domain.Entities;
using CoachInterv.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CoachInterv.Infrastructure.Persistence.Configurations;

public class DiscoverySessionConfiguration
    : IEntityTypeConfiguration<DiscoverySession>
{
    public void Configure(EntityTypeBuilder<DiscoverySession> builder)
    {
        builder.ToTable("DiscoverySessions");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Status)
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(x => x.RoomName)
            .HasMaxLength(150);

        builder.Property(x => x.StartedAtUtc);

        builder.Property(x => x.CompletedAtUtc);

        builder.Property(x => x.CreatedAtUtc)
            .IsRequired();

        builder.Property(x => x.UpdatedAtUtc);
        builder.Property(x => x.CompletedFields)
    .HasColumnType("jsonb")
    .HasDefaultValueSql("'[]'::jsonb")
    .IsRequired();

        builder.Property(x => x.MissingFields)
            .HasColumnType("jsonb")
            .HasDefaultValueSql("'[]'::jsonb")
            .IsRequired();

        builder.Property(x => x.NotApplicableFields)
            .HasColumnType("jsonb")
            .HasDefaultValueSql("'[]'::jsonb")
            .IsRequired();

        // A user can have multiple discovery sessions.
        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => x.UserId);

        builder.HasIndex(x => x.Status);
    }
}