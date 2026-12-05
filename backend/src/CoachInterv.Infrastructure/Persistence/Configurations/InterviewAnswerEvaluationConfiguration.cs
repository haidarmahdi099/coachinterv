using CoachInterv.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CoachInterv.Infrastructure.Persistence.Configurations;

public class InterviewAnswerEvaluationConfiguration
    : IEntityTypeConfiguration<InterviewAnswerEvaluation>
{
    public void Configure(EntityTypeBuilder<InterviewAnswerEvaluation> builder)
    {
        builder.ToTable("InterviewAnswerEvaluations", table =>
        {
            table.HasCheckConstraint(
                "CK_InterviewAnswerEvaluations_Score",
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

        builder.Property(x => x.MissingConcepts)
            .HasColumnType("jsonb")
            .IsRequired();

        builder.Property(x => x.Recommendations)
            .HasColumnType("jsonb")
            .IsRequired();

        builder.HasOne(x => x.InterviewEvaluation)
            .WithMany(x => x.AnswerEvaluations)
            .HasForeignKey(x => x.InterviewEvaluationId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.QuestionMessage)
            .WithMany()
            .HasForeignKey(x => x.QuestionMessageId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.CandidateMessage)
            .WithMany()
            .HasForeignKey(x => x.CandidateMessageId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.InterviewPlanTopic)
            .WithMany()
            .HasForeignKey(x => x.InterviewPlanTopicId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => new
        {
            x.InterviewEvaluationId,
            x.CandidateMessageId
        }).IsUnique();

        builder.HasIndex(x => x.QuestionMessageId);

        builder.HasIndex(x => x.InterviewPlanTopicId);
    }
}