using FairHire.Domain.Entities;
using FairHire.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using ApplicationEntity = FairHire.Domain.Entities.Application;

namespace FairHire.Infrastructure.Data;

public sealed class FairHireDbContext : IdentityDbContext<ApplicationUser, ApplicationRole, Guid>
{
    public FairHireDbContext(DbContextOptions<FairHireDbContext> options)
        : base(options)
    {
    }

    public DbSet<Job> Jobs => Set<Job>();

    public DbSet<Candidate> Candidates => Set<Candidate>();

    public DbSet<CandidateProfile> CandidateProfiles => Set<CandidateProfile>();

    public DbSet<CandidateSkill> CandidateSkills => Set<CandidateSkill>();

    public DbSet<CandidateCertification> CandidateCertifications => Set<CandidateCertification>();

    public DbSet<CandidateLanguage> CandidateLanguages => Set<CandidateLanguage>();

    public DbSet<ApplicationEntity> Applications => Set<ApplicationEntity>();

    public DbSet<BlindProfile> BlindProfiles => Set<BlindProfile>();

    public DbSet<BlindProfileSkill> BlindProfileSkills => Set<BlindProfileSkill>();

    public DbSet<BlindProfileCertification> BlindProfileCertifications => Set<BlindProfileCertification>();

    public DbSet<BlindProfileLanguage> BlindProfileLanguages => Set<BlindProfileLanguage>();

    public DbSet<PipelineEvent> PipelineEvents => Set<PipelineEvent>();

    public DbSet<CandidateEvaluation> CandidateEvaluations => Set<CandidateEvaluation>();

    public DbSet<DiversitySurvey> DiversitySurveys => Set<DiversitySurvey>();

    public DbSet<JobSelectionCriterion> JobSelectionCriteria => Set<JobSelectionCriterion>();

    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        base.OnModelCreating(modelBuilder);

        modelBuilder.HasDefaultSchema("dbo");

        modelBuilder.Entity<ApplicationUser>().ToTable("Users", "identity");
        modelBuilder.Entity<ApplicationRole>().ToTable("Roles", "identity");
        modelBuilder.Entity<IdentityUserRole<Guid>>().ToTable("UserRoles", "identity");
        modelBuilder.Entity<IdentityUserClaim<Guid>>().ToTable("UserClaims", "identity");
        modelBuilder.Entity<IdentityUserLogin<Guid>>().ToTable("UserLogins", "identity");
        modelBuilder.Entity<IdentityUserToken<Guid>>().ToTable("UserTokens", "identity");
        modelBuilder.Entity<IdentityRoleClaim<Guid>>().ToTable("RoleClaims", "identity");
        modelBuilder.Entity<RefreshToken>().ToTable("RefreshTokens", "identity");

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(FairHireDbContext).Assembly);
    }
}
