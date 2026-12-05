using CoachInterv.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CoachInterv.Infrastructure.Persistence.Configurations;

public class InterviewPlanTopicConfiguration
    : IEntityTypeConfiguration<InterviewPlanTopic>
{
    public void Configure(EntityTypeBuilder<InterviewPlanTopic> builder)
    {
        builder.ToTable("InterviewPlanTopics");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Name)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(x => x.Description)
            .HasMaxLength(2000);

        builder.Property(x => x.Objective)
            .HasMaxLength(1000);

        builder.Property(x => x.Sequence)
            .IsRequired();

        builder.Property(x => x.ExpectedProficiencyLevel);

        builder.HasOne(x => x.InterviewPlan)
            .WithMany(x => x.Topics)
            .HasForeignKey(x => x.InterviewPlanId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => new
        {
            x.InterviewPlanId,
            x.Sequence
        }).IsUnique();
    }
}