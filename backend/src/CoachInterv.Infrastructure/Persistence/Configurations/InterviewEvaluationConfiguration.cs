using CoachInterv.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CoachInterv.Infrastructure.Persistence.Configurations;

public class InterviewEvaluationConfiguration
    : IEntityTypeConfiguration<InterviewEvaluation>
{
    public void Configure(EntityTypeBuilder<InterviewEvaluation> builder)
    {
        builder.ToTable("InterviewEvaluations", table =>
        {
            table.HasCheckConstraint(
                "CK_InterviewEvaluations_OverallScore",
                "\"OverallScore\" >= 0 AND \"OverallScore\" <= 100");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.OverallScore)
            .HasPrecision(5, 2)
            .IsRequired();

        builder.Property(x => x.OverallFeedback)
            .HasColumnType("text")
            .IsRequired();

        builder.Property(x => x.Strengths)
            .HasColumnType("jsonb")
            .IsRequired();

        builder.Property(x => x.AreasForImprovement)
            .HasColumnType("jsonb")
            .IsRequired();

        builder.Property(x => x.Recommendations)
            .HasColumnType("jsonb")
            .IsRequired();

        builder.Property(x => x.CreatedAtUtc)
            .IsRequired();

        builder.HasOne(x => x.InterviewSession)
            .WithOne(x => x.Evaluation)
            .HasForeignKey<InterviewEvaluation>(
                x => x.InterviewSessionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => x.InterviewSessionId)
            .IsUnique();
    }
}