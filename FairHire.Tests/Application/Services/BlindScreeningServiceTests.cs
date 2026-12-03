using System.Reflection;
using FairHire.Application.Common;
using FairHire.Application.Common.Exceptions;
using FairHire.Application.DTOs.BlindScreening;
using FairHire.Application.Services;
using FairHire.Application.Validators.BlindScreening;
using FairHire.Domain.Entities;
using FairHire.Tests.Helpers;
using ApplicationEntity = FairHire.Domain.Entities.Application;

namespace FairHire.Tests.Application.Services;

public sealed class BlindScreeningServiceTests
{
    private static readonly HashSet<string> ForbiddenDtoProperties = new(StringComparer.OrdinalIgnoreCase)
    {
        "FullName",
        "Email",
        "Phone",
        "CPF",
        "Address",
        "DateOfBirth",
        "Gender",
        "RaceOrEthnicity",
        "DisabilityStatus",
        "CandidateId"
    };

    [Fact]
    public async Task CreateBlindProfileAsync_WithValidApplication_CreatesAnonymizedProfile()
    {
        var context = CreateContext();
        var actorId = Guid.NewGuid();

        var profileId = await context.Service.CreateBlindProfileAsync(
            new CreateBlindProfileRequest(context.Application.Id, actorId));

        var profile = Assert.Single(context.BlindProfileRepository.Profiles);
        Assert.Equal(profileId, profile.Id);
        Assert.StartsWith("ANON-", profile.AnonymousCandidateCode);
        Assert.DoesNotContain(context.Candidate.Id.ToString(), profile.AnonymousCandidateCode);
        Assert.DoesNotContain(context.Candidate.Email, profile.ProfessionalSummary);
        Assert.DoesNotContain(context.Candidate.FullName, profile.ProfessionalSummary);
        Assert.Contains("[REDACTED]", profile.ProfessionalSummary);
        Assert.Single(profile.Skills);
        Assert.Single(profile.Certifications);
        Assert.Single(profile.Languages);
        Assert.Single(context.AuditLogRepository.AuditLogs);
        Assert.Equal(actorId, context.AuditLogRepository.AuditLogs[0].ActorId);
        Assert.Equal(1, context.UnitOfWork.SaveChangesCount);
    }

    [Fact]
    public async Task CreateBlindProfileAsync_WhenProfileAlreadyExists_IsIdempotent()
    {
        var context = CreateContext();
        var existing = new BlindProfile(context.Application.Id, "ANON-EXISTING", null, 1, null);
        context.BlindProfileRepository.Profiles.Add(existing);

        var profileId = await context.Service.CreateBlindProfileAsync(
            new CreateBlindProfileRequest(context.Application.Id, Guid.NewGuid()));

        Assert.Equal(existing.Id, profileId);
        Assert.Single(context.BlindProfileRepository.Profiles);
        Assert.Empty(context.AuditLogRepository.AuditLogs);
        Assert.Equal(0, context.UnitOfWork.SaveChangesCount);
    }

    [Fact]
    public async Task CreateBlindProfileAsync_WhenApplicationDoesNotExist_ThrowsNotFoundException()
    {
        var context = CreateContext();

        await Assert.ThrowsAsync<NotFoundException>(() =>
            context.Service.CreateBlindProfileAsync(
                new CreateBlindProfileRequest(Guid.NewGuid(), Guid.NewGuid())));
    }

    [Fact]
    public async Task CreateBlindProfileAsync_WhenCandidateDoesNotExist_ThrowsNotFoundException()
    {
        var context = CreateContext();
        context.CandidateRepository.Candidates.Clear();

        await Assert.ThrowsAsync<NotFoundException>(() =>
            context.Service.CreateBlindProfileAsync(
                new CreateBlindProfileRequest(context.Application.Id, Guid.NewGuid())));
    }

    [Fact]
    public async Task CreateBlindProfileAsync_WhenCandidateProfileDoesNotExist_ThrowsNotFoundException()
    {
        var context = CreateContext();
        context.CandidateProfileRepository.Profiles.Clear();

        await Assert.ThrowsAsync<NotFoundException>(() =>
            context.Service.CreateBlindProfileAsync(
                new CreateBlindProfileRequest(context.Application.Id, Guid.NewGuid())));
    }

    [Fact]
    public async Task CreateBlindProfileAsync_WhenAnonymousCodeCollides_RetriesUntilUnique()
    {
        var context = CreateContext();
        context.BlindProfileRepository.FailAnonymousCodeChecksBeforeSuccess = 3;

        await context.Service.CreateBlindProfileAsync(
            new CreateBlindProfileRequest(context.Application.Id, Guid.NewGuid()));

        Assert.Equal(4, context.BlindProfileRepository.AnonymousCodeExistsCalls);
        Assert.Single(context.BlindProfileRepository.Profiles);
    }

    [Fact]
    public async Task CreateBlindProfileAsync_WhenAnonymousCodeCannotBeGenerated_ThrowsConflictException()
    {
        var context = CreateContext();
        context.BlindProfileRepository.FailAnonymousCodeChecksBeforeSuccess = 5;

        await Assert.ThrowsAsync<ConflictException>(() =>
            context.Service.CreateBlindProfileAsync(
                new CreateBlindProfileRequest(context.Application.Id, Guid.NewGuid())));

        Assert.Equal(5, context.BlindProfileRepository.AnonymousCodeExistsCalls);
        Assert.Empty(context.BlindProfileRepository.Profiles);
    }

    [Fact]
    public async Task CreateBlindProfileAsync_WithPrimitiveOverload_UsesSystemActor()
    {
        var context = CreateContext();

        await context.Service.CreateBlindProfileAsync(context.Application.Id);

        Assert.Equal(SystemActors.BlindScreening, context.AuditLogRepository.AuditLogs[0].ActorId);
    }

    [Fact]
    public async Task GetBlindProfileAsync_ReturnsDtoWithoutPersonalIdentifiers()
    {
        var context = CreateContext();
        await context.Service.CreateBlindProfileAsync(
            new CreateBlindProfileRequest(context.Application.Id, Guid.NewGuid()));

        var dto = await context.Service.GetBlindProfileAsync(context.Application.Id);

        Assert.NotNull(dto);
        Assert.StartsWith("ANON-", dto.AnonymousCandidateCode);
        Assert.Single(dto.Skills);
        Assert.Single(dto.Certifications);
        Assert.Single(dto.Languages);

        var exposedProperties = typeof(BlindProfileDto)
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Select(property => property.Name);

        Assert.DoesNotContain(exposedProperties, name => ForbiddenDtoProperties.Contains(name));
    }

    [Fact]
    public async Task GetBlindProfileAsync_WhenMissing_ReturnsNull()
    {
        var context = CreateContext();

        var dto = await context.Service.GetBlindProfileAsync(context.Application.Id);

        Assert.Null(dto);
    }

    private static TestContext CreateContext()
    {
        var applicationRepository = new FakeApplicationRepository();
        var candidateRepository = new FakeCandidateRepository();
        var candidateProfileRepository = new FakeCandidateProfileRepository();
        var blindProfileRepository = new FakeBlindProfileRepository();
        var candidateEvaluationRepository = new FakeCandidateEvaluationRepository();
        var auditLogRepository = new FakeAuditLogRepository();
        var unitOfWork = new FakeUnitOfWork();

        var candidate = new Candidate(
            "Alice Silva",
            "alice@example.com",
            "+55 11 99999-9999",
            "123.456.789-00",
            "Rua das Flores, 100");

        var application = new ApplicationEntity(candidate.Id, Guid.NewGuid());

        var candidateProfile = new CandidateProfile(
            candidate.Id,
            "Computer Science",
            5,
            "Alice Silva alice@example.com +55 11 99999-9999 123.456.789-00 builds distributed systems.");

        candidateProfile.AddSkill(new CandidateSkill(candidateProfile.Id, "C#", "Advanced"));
        candidateProfile.AddCertification(new CandidateCertification(
            candidateProfile.Id,
            "Azure Developer",
            "Microsoft"));
        candidateProfile.AddLanguage(new CandidateLanguage(candidateProfile.Id, "English", "Advanced"));

        candidateRepository.Candidates.Add(candidate);
        candidateProfileRepository.Profiles.Add(candidateProfile);
        applicationRepository.Applications.Add(application);

        var service = new BlindScreeningService(
            applicationRepository,
            candidateRepository,
            candidateProfileRepository,
            blindProfileRepository,
            candidateEvaluationRepository,
            auditLogRepository,
            unitOfWork,
            new CreateBlindProfileRequestValidator(),
            new SubmitEvaluationRequestValidator());

        return new TestContext(
            service,
            applicationRepository,
            candidateRepository,
            candidateProfileRepository,
            blindProfileRepository,
            candidateEvaluationRepository,
            auditLogRepository,
            unitOfWork,
            candidate,
            application);
    }

    private sealed record TestContext(
        BlindScreeningService Service,
        FakeApplicationRepository ApplicationRepository,
        FakeCandidateRepository CandidateRepository,
        FakeCandidateProfileRepository CandidateProfileRepository,
        FakeBlindProfileRepository BlindProfileRepository,
        FakeCandidateEvaluationRepository CandidateEvaluationRepository,
        FakeAuditLogRepository AuditLogRepository,
        FakeUnitOfWork UnitOfWork,
        Candidate Candidate,
        ApplicationEntity Application);
}

