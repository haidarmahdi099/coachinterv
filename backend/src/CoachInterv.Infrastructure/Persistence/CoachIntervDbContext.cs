
using CoachInterv.Domain.Entities;
using CoachInterv.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
namespace CoachInterv.Infrastructure.Persistence;

public class CoachIntervDbContext
    : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>
{
    public CoachIntervDbContext(
        DbContextOptions<CoachIntervDbContext> options)
        : base(options)
    {
    }

    public DbSet<EmailVerificationCode> EmailVerificationCodes
   => Set<EmailVerificationCode>();

    public DbSet<RefreshToken> RefreshTokens
        => Set<RefreshToken>();
    public DbSet<PasswordResetCode> PasswordResetCodes
    => Set<PasswordResetCode>();
    public DbSet<CoachInterv.Domain.Entities.CandidateProfile> CandidateProfiles
    => Set<CoachInterv.Domain.Entities.CandidateProfile>();

    public DbSet<CandidateSkill> CandidateSkills => Set<CandidateSkill>();

    public DbSet<CandidateProject> CandidateProjects => Set<CandidateProject>();

    public DbSet<DiscoverySession> DiscoverySessions
    => Set<DiscoverySession>();
    public DbSet<DiscoveryMessage> DiscoveryMessages => Set<DiscoveryMessage>();

    public DbSet<InterviewPlan> InterviewPlans
    => Set<InterviewPlan>();

    public DbSet<InterviewPlanTopic> InterviewPlanTopics
        => Set<InterviewPlanTopic>();

    public DbSet<InterviewSession> InterviewSessions
    => Set<InterviewSession>();

    public DbSet<InterviewMessage> InterviewMessages
        => Set<InterviewMessage>();

    public DbSet<InterviewEvaluation> InterviewEvaluations
    => Set<InterviewEvaluation>();

    public DbSet<InterviewTopicEvaluation> InterviewTopicEvaluations
        => Set<InterviewTopicEvaluation>();

    public DbSet<InterviewAnswerEvaluation> InterviewAnswerEvaluations
        => Set<InterviewAnswerEvaluation>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(
    typeof(CoachIntervDbContext).Assembly);

    }

}
