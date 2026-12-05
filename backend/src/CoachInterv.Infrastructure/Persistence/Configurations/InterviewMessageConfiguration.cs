using CoachInterv.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CoachInterv.Infrastructure.Persistence.Configurations;

public class InterviewMessageConfiguration
    : IEntityTypeConfiguration<InterviewMessage>
{
    public void Configure(EntityTypeBuilder<InterviewMessage> builder)
    {
        builder.ToTable("InterviewMessages");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Role)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(x => x.Action)
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(x => x.Content)
            .HasColumnType("text")
            .IsRequired();
        builder.Property(x => x.VoiceEventId)
    .HasMaxLength(150);

        builder.HasIndex(x => new
        {
            x.InterviewSessionId,
            x.VoiceEventId
        })
        .IsUnique();
        builder.Property(x => x.CreatedAtUtc)
            .IsRequired();

        builder.HasOne(x => x.InterviewSession)
            .WithMany(x => x.Messages)
            .HasForeignKey(x => x.InterviewSessionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.InterviewPlanTopic)
            .WithMany()
            .HasForeignKey(x => x.InterviewPlanTopicId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(x => x.ReplyToMessage)
            .WithMany(x => x.Replies)
            .HasForeignKey(x => x.ReplyToMessageId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(x => new
        {
            x.InterviewSessionId,
            x.CreatedAtUtc
        });

        builder.HasIndex(x => x.InterviewPlanTopicId);

        builder.HasIndex(x => x.ReplyToMessageId);
    }
}