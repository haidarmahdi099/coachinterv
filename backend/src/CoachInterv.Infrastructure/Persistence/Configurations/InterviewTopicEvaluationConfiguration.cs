using CoachInterv.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CoachInterv.Infrastructure.Persistence.Configurations;

public class InterviewTopicEvaluationConfiguration
    : IEntityTypeConfiguration<InterviewTopicEvaluation>
{
    public void Configure(EntityTypeBuilder<InterviewTopicEvaluation> builder)
    {
        builder.ToTable("InterviewTopicEvaluations", table =>
        {
            table.HasCheckConstraint(
                "CK_InterviewTopicEvaluations_Score",
                "\"Score\" >= 0 AND \"Score\" <= 100");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Score)
            .HasPrecision(5, 2)
            .IsRequired();

        builder.Property(x => x.Feedback)
            .HasColumnType("text")
            .IsRequired();

        builder.Property(x => x.Strengths)
            .HasColumnType("jsonb")
            .IsRequired();

        builder.Property(x => x.KnowledgeGaps)
            .HasColumnType("jsonb")
            .IsRequired();

        builder.Property(x => x.Recommendations)
            .HasColumnType("jsonb")
            .IsRequired();

        builder.HasOne(x => x.InterviewEvaluation)
            .WithMany(x => x.TopicEvaluations)
            .HasForeignKey(x => x.InterviewEvaluationId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.InterviewPlanTopic)
            .WithMany()
            .HasForeignKey(x => x.InterviewPlanTopicId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => new
        {
            x.InterviewEvaluationId,
            x.InterviewPlanTopicId
        }).IsUnique();
    }
}