using FairHire.Domain.Entities;
using FairHire.Infrastructure.Data;
using FairHire.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;

namespace FairHire.Tests.Infrastructure;

public sealed class FairHireDbContextModelTests
{
    [Theory]
    [InlineData(typeof(Job), "Jobs", "dbo")]
    [InlineData(typeof(Candidate), "Candidates", "dbo")]
    [InlineData(typeof(CandidateProfile), "CandidateProfiles", "dbo")]
    [InlineData(typeof(CandidateSkill), "CandidateSkills", "dbo")]
    [InlineData(typeof(CandidateCertification), "CandidateCertifications", "dbo")]
    [InlineData(typeof(CandidateLanguage), "CandidateLanguages", "dbo")]
    [InlineData(typeof(FairHire.Domain.Entities.Application), "Applications", "dbo")]
    [InlineData(typeof(BlindProfile), "BlindProfiles", "dbo")]
    [InlineData(typeof(BlindProfileSkill), "BlindProfileSkills", "dbo")]
    [InlineData(typeof(BlindProfileCertification), "BlindProfileCertifications", "dbo")]
    [InlineData(typeof(BlindProfileLanguage), "BlindProfileLanguages", "dbo")]
    [InlineData(typeof(PipelineEvent), "PipelineEvents", "dbo")]
    [InlineData(typeof(CandidateEvaluation), "CandidateEvaluations", "dbo")]
    [InlineData(typeof(DiversitySurvey), "DiversitySurveys", "privacy")]
    [InlineData(typeof(JobSelectionCriterion), "JobSelectionCriteria", "dbo")]
    [InlineData(typeof(AuditLog), "AuditLogs", "audit")]
    [InlineData(typeof(ApplicationUser), "Users", "identity")]
    [InlineData(typeof(ApplicationRole), "Roles", "identity")]
    [InlineData(typeof(IdentityUserRole<Guid>), "UserRoles", "identity")]
    [InlineData(typeof(IdentityUserClaim<Guid>), "UserClaims", "identity")]
    [InlineData(typeof(IdentityUserLogin<Guid>), "UserLogins", "identity")]
    [InlineData(typeof(IdentityUserToken<Guid>), "UserTokens", "identity")]
    [InlineData(typeof(IdentityRoleClaim<Guid>), "RoleClaims", "identity")]
    [InlineData(typeof(RefreshToken), "RefreshTokens", "identity")]
    public void Model_MapsEntityToExpectedTableAndSchema(
        Type entityClrType,
        string expectedTableName,
        string expectedSchema)
    {
        using var context = CreateContext();

        var entityType = context.Model.FindEntityType(entityClrType);

        Assert.NotNull(entityType);
        Assert.Equal(expectedTableName, entityType.GetTableName());
        Assert.Equal(expectedSchema, entityType.GetSchema());
    }

    [Fact]
    public void Model_UsesCandidateNormalizedColumnsAsStoredComputedColumns()
    {
        using var context = CreateContext();
        var candidate = context.Model.FindEntityType(typeof(Candidate));

        Assert.NotNull(candidate);

        var normalizedEmail = candidate.FindProperty("NormalizedEmail");
        var normalizedCpf = candidate.FindProperty("NormalizedCpf");

        Assert.NotNull(normalizedEmail);
        Assert.NotNull(normalizedCpf);
        Assert.Equal("UPPER(LTRIM(RTRIM([Email])))", normalizedEmail.GetComputedColumnSql());
        Assert.Equal(
            "REPLACE(REPLACE(REPLACE([CPF], '.', ''), '-', ''), ' ', '')",
            normalizedCpf.GetComputedColumnSql());
        Assert.True(normalizedEmail.GetIsStored());
        Assert.True(normalizedCpf.GetIsStored());
    }

    [Fact]
    public void Model_EnforcesCandidateEmailAndCpfUniqueness()
    {
        using var context = CreateContext();
        var candidate = context.Model.FindEntityType(typeof(Candidate));

        Assert.NotNull(candidate);

        var emailIndex = candidate.GetIndexes()
            .Single(index => index.Properties.Count == 1 && index.Properties[0].Name == "NormalizedEmail");
        var cpfIndex = candidate.GetIndexes()
            .Single(index => index.Properties.Count == 1 && index.Properties[0].Name == "NormalizedCpf");

        Assert.True(emailIndex.IsUnique);
        Assert.Equal("UX_Candidates_NormalizedEmail", emailIndex.GetDatabaseName());
        Assert.True(cpfIndex.IsUnique);
        Assert.Equal("UX_Candidates_NormalizedCpf", cpfIndex.GetDatabaseName());
        Assert.Equal("[CPF] IS NOT NULL", cpfIndex.GetFilter());
    }

    [Theory]
    [InlineData(typeof(CandidateEvaluation), "TechnicalScore")]
    [InlineData(typeof(CandidateEvaluation), "ExperienceScore")]
    [InlineData(typeof(CandidateEvaluation), "ProblemSolvingScore")]
    [InlineData(typeof(CandidateEvaluation), "CommunicationScore")]
    [InlineData(typeof(CandidateEvaluation), "OverallScore")]
    [InlineData(typeof(JobSelectionCriterion), "Weight")]
    public void Model_ConfiguresDecimalPrecision(Type entityClrType, string propertyName)
    {
        using var context = CreateContext();
        var entityType = context.Model.FindEntityType(entityClrType);

        Assert.NotNull(entityType);

        var property = entityType.FindProperty(propertyName);

        Assert.NotNull(property);
        Assert.Equal(5, property.GetPrecision());
        Assert.Equal(2, property.GetScale());
    }

    [Theory]
    [InlineData(typeof(Job), "Status")]
    [InlineData(typeof(FairHire.Domain.Entities.Application), "CurrentStage")]
    [InlineData(typeof(FairHire.Domain.Entities.Application), "Status")]
    [InlineData(typeof(BlindProfile), "EvaluationStatus")]
    [InlineData(typeof(PipelineEvent), "PreviousStage")]
    [InlineData(typeof(PipelineEvent), "NewStage")]
    public void Model_StoresEnumsAsStrings(Type entityClrType, string propertyName)
    {
        using var context = CreateContext();
        var entityType = context.Model.FindEntityType(entityClrType);

        Assert.NotNull(entityType);

        var property = entityType.FindProperty(propertyName);

        Assert.NotNull(property);
        Assert.Equal(typeof(string), property.GetProviderClrType());
        Assert.Equal(20, property.GetMaxLength());
    }

    [Theory]
    [InlineData(typeof(CandidateProfile), typeof(Candidate), DeleteBehavior.Cascade)]
    [InlineData(typeof(CandidateCertification), typeof(CandidateProfile), DeleteBehavior.Cascade)]
    [InlineData(typeof(CandidateLanguage), typeof(CandidateProfile), DeleteBehavior.Cascade)]
    [InlineData(typeof(CandidateSkill), typeof(CandidateProfile), DeleteBehavior.Cascade)]
    [InlineData(typeof(DiversitySurvey), typeof(Candidate), DeleteBehavior.Cascade)]
    [InlineData(typeof(JobSelectionCriterion), typeof(Job), DeleteBehavior.Cascade)]
    [InlineData(typeof(FairHire.Domain.Entities.Application), typeof(Candidate), DeleteBehavior.Restrict)]
    [InlineData(typeof(FairHire.Domain.Entities.Application), typeof(Job), DeleteBehavior.Restrict)]
    [InlineData(typeof(BlindProfile), typeof(FairHire.Domain.Entities.Application), DeleteBehavior.Restrict)]
    [InlineData(typeof(BlindProfileSkill), typeof(BlindProfile), DeleteBehavior.Cascade)]
    [InlineData(typeof(BlindProfileCertification), typeof(BlindProfile), DeleteBehavior.Cascade)]
    [InlineData(typeof(BlindProfileLanguage), typeof(BlindProfile), DeleteBehavior.Cascade)]
    [InlineData(typeof(PipelineEvent), typeof(FairHire.Domain.Entities.Application), DeleteBehavior.Restrict)]
    [InlineData(typeof(CandidateEvaluation), typeof(FairHire.Domain.Entities.Application), DeleteBehavior.Restrict)]
    public void Model_ConfiguresExpectedDeleteBehavior(
        Type dependentClrType,
        Type principalClrType,
        DeleteBehavior expectedDeleteBehavior)
    {
        using var context = CreateContext();
        var dependent = context.Model.FindEntityType(dependentClrType);

        Assert.NotNull(dependent);

        var foreignKey = dependent.GetForeignKeys()
            .Single(key => key.PrincipalEntityType.ClrType == principalClrType);

        Assert.Equal(expectedDeleteBehavior, foreignKey.DeleteBehavior);
    }

    [Theory]
    [InlineData(typeof(Job), "CK_Jobs_Status")]
    [InlineData(typeof(CandidateProfile), "CK_CandidateProfiles_YearsOfExperience")]
    [InlineData(typeof(FairHire.Domain.Entities.Application), "CK_Applications_CurrentStage")]
    [InlineData(typeof(FairHire.Domain.Entities.Application), "CK_Applications_Status")]
    [InlineData(typeof(BlindProfile), "CK_BlindProfiles_EvaluationStatus")]
    [InlineData(typeof(BlindProfile), "CK_BlindProfiles_YearsOfExperience")]
    [InlineData(typeof(PipelineEvent), "CK_PipelineEvents_PreviousStage")]
    [InlineData(typeof(PipelineEvent), "CK_PipelineEvents_NewStage")]
    [InlineData(typeof(PipelineEvent), "CK_PipelineEvents_StageChanged")]
    [InlineData(typeof(CandidateEvaluation), "CK_CandidateEvaluations_Scores")]
    [InlineData(typeof(DiversitySurvey), "CK_DiversitySurveys_Consent")]
    [InlineData(typeof(JobSelectionCriterion), "CK_JobSelectionCriteria_Weight")]
    [InlineData(typeof(CandidateCertification), "CK_CandidateCertifications_Dates")]
    public void Model_ConfiguresExpectedCheckConstraints(Type entityClrType, string constraintName)
    {
        using var context = CreateContext();
        var designTimeModel = context.GetService<IDesignTimeModel>().Model;
        var entityType = designTimeModel.FindEntityType(entityClrType);

        Assert.NotNull(entityType);
        Assert.Contains(entityType.GetCheckConstraints(), constraint => constraint.Name == constraintName);
    }

    [Fact]
    public void Model_UsesApplicationGeneratedKeys()
    {
        Type[] entityTypes =
        [
            typeof(Job),
            typeof(Candidate),
            typeof(CandidateProfile),
            typeof(CandidateSkill),
            typeof(CandidateCertification),
            typeof(CandidateLanguage),
            typeof(FairHire.Domain.Entities.Application),
            typeof(BlindProfile),
            typeof(BlindProfileSkill),
            typeof(BlindProfileCertification),
            typeof(BlindProfileLanguage),
            typeof(PipelineEvent),
            typeof(CandidateEvaluation),
            typeof(DiversitySurvey),
            typeof(JobSelectionCriterion),
            typeof(AuditLog)
        ];

        using var context = CreateContext();

        foreach (var entityClrType in entityTypes)
        {
            var entityType = context.Model.FindEntityType(entityClrType);

            Assert.NotNull(entityType);

            var keyProperty = Assert.Single(entityType.FindPrimaryKey()!.Properties);

            Assert.Equal(ValueGenerated.Never, keyProperty.ValueGenerated);
        }
    }

    private static FairHireDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<FairHireDbContext>()
            .UseSqlServer(
                "Server=(localdb)\\MSSQLLocalDB;Database=FairHireModelTests;Trusted_Connection=True;TrustServerCertificate=True")
            .Options;

        return new FairHireDbContext(options);
    }
}
