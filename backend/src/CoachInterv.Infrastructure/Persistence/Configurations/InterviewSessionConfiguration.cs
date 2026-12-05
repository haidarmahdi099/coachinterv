using CoachInterv.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CoachInterv.Infrastructure.Persistence.Configurations;

public class InterviewSessionConfiguration
    : IEntityTypeConfiguration<InterviewSession>
{
    public void Configure(EntityTypeBuilder<InterviewSession> builder)
    {
        builder.ToTable("InterviewSessions");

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

        builder.HasOne(x => x.InterviewPlan)
            .WithMany(x => x.Sessions)
            .HasForeignKey(x => x.InterviewPlanId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => x.InterviewPlanId);

        builder.HasIndex(x => x.Status);
    }
}