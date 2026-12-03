using FairHire.Application.Common;
using FairHire.Application.Common.Anonymization;
using FairHire.Application.Common.Exceptions;
using FairHire.Application.Common.Pagination;
using FairHire.Application.Common.Validation;
using FairHire.Application.DTOs.BlindScreening;
using FairHire.Application.Interfaces.Repositories;
using FairHire.Application.Interfaces.Services;
using FairHire.Application.Mapping;
using FairHire.Domain.Entities;
using FairHire.Domain.Enums;
using FluentValidation;

namespace FairHire.Application.Services;

public sealed class BlindScreeningService : IBlindScreeningService
{
    private const int MaximumCodeGenerationAttempts = 5;

    private readonly IApplicationRepository _applicationRepository;
    private readonly ICandidateRepository _candidateRepository;
    private readonly ICandidateProfileRepository _candidateProfileRepository;
    private readonly IBlindProfileRepository _blindProfileRepository;
    private readonly ICandidateEvaluationRepository _candidateEvaluationRepository;
    private readonly IAuditLogRepository _auditLogRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<CreateBlindProfileRequest> _validator;
    private readonly IValidator<SubmitEvaluationRequest> _evaluationValidator;

    public BlindScreeningService(
        IApplicationRepository applicationRepository,
        ICandidateRepository candidateRepository,
        ICandidateProfileRepository candidateProfileRepository,
        IBlindProfileRepository blindProfileRepository,
        ICandidateEvaluationRepository candidateEvaluationRepository,
        IAuditLogRepository auditLogRepository,
        IUnitOfWork unitOfWork,
        IValidator<CreateBlindProfileRequest> validator,
        IValidator<SubmitEvaluationRequest> evaluationValidator)
    {
        ArgumentNullException.ThrowIfNull(applicationRepository);
        ArgumentNullException.ThrowIfNull(candidateRepository);
        ArgumentNullException.ThrowIfNull(candidateProfileRepository);
        ArgumentNullException.ThrowIfNull(blindProfileRepository);
        ArgumentNullException.ThrowIfNull(candidateEvaluationRepository);
        ArgumentNullException.ThrowIfNull(auditLogRepository);
        ArgumentNullException.ThrowIfNull(unitOfWork);
        ArgumentNullException.ThrowIfNull(validator);
        ArgumentNullException.ThrowIfNull(evaluationValidator);

        _applicationRepository = applicationRepository;
        _candidateRepository = candidateRepository;
        _candidateProfileRepository = candidateProfileRepository;
        _blindProfileRepository = blindProfileRepository;
        _candidateEvaluationRepository = candidateEvaluationRepository;
        _auditLogRepository = auditLogRepository;
        _unitOfWork = unitOfWork;
        _validator = validator;
        _evaluationValidator = evaluationValidator;
    }

    public async Task<Guid> CreateBlindProfileAsync(Guid applicationId, CancellationToken cancellationToken = default)
    {
        var result = await CreateBlindProfileWithResultAsync(
            new CreateBlindProfileRequest(applicationId, SystemActors.BlindScreening),
            cancellationToken);

        return result.Profile.Id;
    }

    public async Task<Guid> CreateBlindProfileAsync(
        CreateBlindProfileRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await CreateBlindProfileWithResultAsync(request, cancellationToken);
        return result.Profile.Id;
    }

    public async Task<BlindProfileCreationResult> CreateBlindProfileWithResultAsync(
        CreateBlindProfileRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        await _validator.EnsureValidAsync(request, cancellationToken);

        var application = await _applicationRepository.GetByIdAsync(request.ApplicationId, cancellationToken);

        if (application is null)
        {
            throw new NotFoundException("Application", request.ApplicationId);
        }

        var existingProfile = await _blindProfileRepository.GetByApplicationIdWithDetailsAsync(
            application.Id,
            cancellationToken);

        if (existingProfile is not null)
        {
            return new BlindProfileCreationResult(BlindProfileMapper.ToDto(existingProfile), false);
        }

        var candidate = await _candidateRepository.GetByIdAsync(application.CandidateId, cancellationToken);

        if (candidate is null)
        {
            throw new NotFoundException(nameof(Candidate), application.CandidateId);
        }

        var candidateProfile = await _candidateProfileRepository.GetByCandidateIdWithDetailsAsync(
            application.CandidateId,
            cancellationToken);

        if (candidateProfile is null)
        {
            throw new NotFoundException(nameof(CandidateProfile), application.CandidateId);
        }

        var anonymousCode = await GenerateUniqueCodeAsync(cancellationToken);
        var blindProfile = new BlindProfile(
            application.Id,
            anonymousCode,
            PiiSanitizer.SanitizeText(candidateProfile.Education, candidate),
            candidateProfile.YearsOfExperience,
            PiiSanitizer.SanitizeText(candidateProfile.ProfessionalSummary, candidate));

        foreach (var skill in candidateProfile.Skills)
        {
            blindProfile.AddSkill(new BlindProfileSkill(blindProfile.Id, skill.Name, skill.ProficiencyLevel));
        }

        foreach (var certification in candidateProfile.Certifications)
        {
            blindProfile.AddCertification(new BlindProfileCertification(
                blindProfile.Id,
                certification.Name,
                certification.Issuer));
        }

        foreach (var language in candidateProfile.Languages)
        {
            blindProfile.AddLanguage(new BlindProfileLanguage(
                blindProfile.Id,
                language.Language,
                language.ProficiencyLevel));
        }

        await _blindProfileRepository.AddAsync(blindProfile, cancellationToken);

        var auditLog = AuditLog.Create(
            request.ActorId,
            "BlindProfileCreated",
            nameof(BlindProfile),
            blindProfile.Id,
            "Anonymous screening profile created.");

        await _auditLogRepository.AddAsync(auditLog, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new BlindProfileCreationResult(BlindProfileMapper.ToDto(blindProfile), true);
    }

    public async Task<BlindProfileDto?> GetBlindProfileAsync(
        Guid applicationId,
        CancellationToken cancellationToken = default)
    {
        var profile = await _blindProfileRepository.GetByApplicationIdWithDetailsAsync(applicationId, cancellationToken);

        return profile is null ? null : BlindProfileMapper.ToDto(profile);
    }

    public async Task<PagedResult<BlindProfileDto>> ListBlindProfilesAsync(
        PaginationRequest pagination,
        EvaluationStatus? evaluationStatus,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(pagination);

        var result = await _blindProfileRepository.GetPagedAsync(pagination, evaluationStatus, cancellationToken);
        var items = result.Items.Select(BlindProfileMapper.ToDto).ToArray();

        return new PagedResult<BlindProfileDto>(items, result.Page, result.PageSize, result.TotalItems);
    }

    public async Task<CandidateEvaluationDto> SubmitEvaluationAsync(
        SubmitEvaluationRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        await _evaluationValidator.EnsureValidAsync(request, cancellationToken);

        var application = await _applicationRepository.GetByIdAsync(request.ApplicationId, cancellationToken);

        if (application is null)
        {
            throw new NotFoundException("Application", request.ApplicationId);
        }

        var evaluation = new CandidateEvaluation(
            request.ApplicationId,
            request.EvaluatorId,
            request.TechnicalScore,
            request.ExperienceScore,
            request.ProblemSolvingScore,
            request.CommunicationScore,
            request.Feedback);

        await _candidateEvaluationRepository.AddAsync(evaluation, cancellationToken);

        var auditLog = AuditLog.Create(
            request.EvaluatorId,
            "CandidateEvaluationSubmitted",
            nameof(CandidateEvaluation),
            evaluation.Id,
            "Competency-based evaluation submitted.");

        await _auditLogRepository.AddAsync(auditLog, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return CandidateEvaluationMapper.ToDto(evaluation);
    }

    private async Task<string> GenerateUniqueCodeAsync(CancellationToken cancellationToken)
    {
        for (var attempt = 0; attempt < MaximumCodeGenerationAttempts; attempt++)
        {
            var code = AnonymousCodeGenerator.Generate();

            if (!await _blindProfileRepository.AnonymousCodeExistsAsync(code, cancellationToken))
            {
                return code;
            }
        }

        throw new ConflictException("Unable to generate a unique anonymous candidate code.");
    }
}
