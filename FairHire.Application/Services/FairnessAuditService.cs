using FairHire.Application.Common.Exceptions;
using FairHire.Application.Common.Pagination;
using FairHire.Application.Common.Validation;
using FairHire.Application.DTOs.FairnessAudit;
using FairHire.Application.Interfaces.Repositories;
using FairHire.Application.Interfaces.Services;
using FairHire.Application.Mapping;
using FairHire.Domain.Entities;
using FairHire.Domain.Exceptions;
using FairHire.Domain.Rules;
using FluentValidation;

namespace FairHire.Application.Services;

public sealed class FairnessAuditService : IFairnessAuditService
{
    private const string DisparityDisclaimer =
        "Indicators are heuristic review prompts only. They are not legal conclusions and must not be used to make automated hiring decisions.";

    private readonly IJobRepository _jobRepository;
    private readonly IJobSelectionCriterionRepository _criterionRepository;
    private readonly IAuditLogRepository _auditLogRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<FairnessAuditRequest> _validator;
    private readonly IValidator<CreateSelectionCriterionRequest> _createValidator;
    private readonly IValidator<UpdateSelectionCriterionRequest> _updateValidator;
    private readonly IValidator<AuditLogQuery> _auditLogValidator;

    public FairnessAuditService(
        IJobRepository jobRepository,
        IJobSelectionCriterionRepository criterionRepository,
        IAuditLogRepository auditLogRepository,
        IUnitOfWork unitOfWork,
        IValidator<FairnessAuditRequest> validator,
        IValidator<CreateSelectionCriterionRequest> createValidator,
        IValidator<UpdateSelectionCriterionRequest> updateValidator,
        IValidator<AuditLogQuery> auditLogValidator)
    {
        ArgumentNullException.ThrowIfNull(jobRepository);
        ArgumentNullException.ThrowIfNull(criterionRepository);
        ArgumentNullException.ThrowIfNull(auditLogRepository);
        ArgumentNullException.ThrowIfNull(unitOfWork);
        ArgumentNullException.ThrowIfNull(validator);
        ArgumentNullException.ThrowIfNull(createValidator);
        ArgumentNullException.ThrowIfNull(updateValidator);
        ArgumentNullException.ThrowIfNull(auditLogValidator);

        _jobRepository = jobRepository;
        _criterionRepository = criterionRepository;
        _auditLogRepository = auditLogRepository;
        _unitOfWork = unitOfWork;
        _validator = validator;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
        _auditLogValidator = auditLogValidator;
    }

    public Task<IReadOnlyCollection<string>> AuditSelectionCriteriaAsync(
        Guid jobId,
        CancellationToken cancellationToken = default)
    {
        return AuditSelectionCriteriaAsync(new FairnessAuditRequest(jobId), cancellationToken);
    }

    public async Task<IReadOnlyCollection<string>> AuditSelectionCriteriaAsync(
        FairnessAuditRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        await _validator.EnsureValidAsync(request, cancellationToken);

        if (!await _jobRepository.ExistsAsync(request.JobId, cancellationToken))
        {
            throw new NotFoundException("Job", request.JobId);
        }

        var criteria = await _criterionRepository.GetByJobIdAsync(request.JobId, cancellationToken);

        if (criteria.Count == 0)
        {
            return new[] { "No selection criteria are configured for this job." };
        }

        var activeCriteria = criteria
            .Where(criterion => criterion.IsActive)
            .ToArray();

        var findings = new List<string>();

        if (activeCriteria.Length == 0)
        {
            findings.Add("No active selection criteria are configured for this job.");
        }
        else
        {
            var totalWeight = activeCriteria.Sum(criterion => criterion.Weight);

            if (totalWeight != SelectionCriteriaRules.RequiredActiveWeightTotal)
            {
                findings.Add(
                    $"Active selection criteria weights total {totalWeight:0.##}%; they must total 100% before finalizing.");
            }

            if (activeCriteria.Length == 1)
            {
                findings.Add(
                    "Only one active selection criterion is configured; use multiple criteria to reduce single-signal bias.");
            }
        }

        var duplicateNames = criteria
            .GroupBy(criterion => criterion.Name.Trim(), StringComparer.OrdinalIgnoreCase)
            .Any(group => group.Count() > 1);

        if (duplicateNames)
        {
            findings.Add("Selection criterion names must be unique; duplicates were found.");
        }

        if (activeCriteria.Any(criterion => string.IsNullOrWhiteSpace(criterion.Description)))
        {
            findings.Add("Some active criteria have no description; descriptions improve consistency of evaluation.");
        }

        return findings;
    }

    public async Task<SelectionCriterionDto> CreateCriterionAsync(
        CreateSelectionCriterionRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        await _createValidator.EnsureValidAsync(request, cancellationToken);

        if (!await _jobRepository.ExistsAsync(request.JobId, cancellationToken))
        {
            throw new NotFoundException("Job", request.JobId);
        }

        var criteria = await _criterionRepository.GetByJobIdAsync(request.JobId, cancellationToken);

        if (criteria.Any(criterion => string.Equals(criterion.Name, request.Name.Trim(), StringComparison.OrdinalIgnoreCase)))
        {
            throw new ConflictException("A selection criterion with this name already exists for the job.");
        }

        EnsureActiveTotal(criteria, request.IsActive, request.Weight, excludedCriterionId: null);

        var criterion = new JobSelectionCriterion(
            request.JobId,
            request.Name,
            request.Weight,
            request.Description,
            request.IsActive);

        await _criterionRepository.AddAsync(criterion, cancellationToken);

        var auditLog = AuditLog.Create(
            request.ActorId,
            "SelectionCriterionCreated",
            nameof(JobSelectionCriterion),
            criterion.Id,
            $"Criterion '{criterion.Name}' created for job {criterion.JobId}.");

        await _auditLogRepository.AddAsync(auditLog, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return SelectionCriterionMapper.ToDto(criterion);
    }

    public async Task<IReadOnlyCollection<SelectionCriterionDto>> GetCriteriaAsync(
        Guid jobId,
        CancellationToken cancellationToken = default)
    {
        if (!await _jobRepository.ExistsAsync(jobId, cancellationToken))
        {
            throw new NotFoundException("Job", jobId);
        }

        var criteria = await _criterionRepository.GetByJobIdAsync(jobId, cancellationToken);
        return criteria.Select(SelectionCriterionMapper.ToDto).ToArray();
    }

    public async Task<SelectionCriterionDto> UpdateCriterionAsync(
        UpdateSelectionCriterionRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        await _updateValidator.EnsureValidAsync(request, cancellationToken);

        if (!await _jobRepository.ExistsAsync(request.JobId, cancellationToken))
        {
            throw new NotFoundException("Job", request.JobId);
        }

        var criterion = await _criterionRepository.GetByIdAsync(request.CriterionId, cancellationToken);

        if (criterion is null || criterion.JobId != request.JobId)
        {
            throw new NotFoundException("SelectionCriterion", request.CriterionId);
        }

        var criteria = await _criterionRepository.GetByJobIdAsync(request.JobId, cancellationToken);

        var duplicateName = criteria.Any(existing =>
            existing.Id != criterion.Id &&
            string.Equals(existing.Name, request.Name.Trim(), StringComparison.OrdinalIgnoreCase));

        if (duplicateName)
        {
            throw new ConflictException("A selection criterion with this name already exists for the job.");
        }

        EnsureActiveTotal(criteria, request.IsActive, request.Weight, criterion.Id);

        criterion.Update(request.Name, request.Weight, request.Description, request.IsActive);

        var auditLog = AuditLog.Create(
            request.ActorId,
            "SelectionCriterionUpdated",
            nameof(JobSelectionCriterion),
            criterion.Id,
            $"Criterion '{criterion.Name}' updated for job {criterion.JobId}.");

        await _auditLogRepository.AddAsync(auditLog, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return SelectionCriterionMapper.ToDto(criterion);
    }

    public async Task<DisparityIndicatorsDto> GetDisparityIndicatorsAsync(
        Guid jobId,
        CancellationToken cancellationToken = default)
    {
        var indicators = await AuditSelectionCriteriaAsync(jobId, cancellationToken);
        return new DisparityIndicatorsDto(jobId, indicators, DisparityDisclaimer);
    }

    public async Task<PagedResult<AuditLogDto>> GetAuditLogsAsync(
        AuditLogQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        await _auditLogValidator.EnsureValidAsync(query, cancellationToken);

        var pagination = new PaginationRequest
        {
            Page = query.Page,
            PageSize = query.PageSize
        };

        var result = await _auditLogRepository.GetPagedAsync(
            pagination,
            query.ActorId,
            query.Action,
            query.EntityType,
            query.From,
            query.To,
            cancellationToken);

        var items = result.Items.Select(AuditLogMapper.ToDto).ToArray();

        return new PagedResult<AuditLogDto>(items, result.Page, result.PageSize, result.TotalItems);
    }

    private static void EnsureActiveTotal(
        IReadOnlyCollection<JobSelectionCriterion> existingCriteria,
        bool isActive,
        decimal weight,
        Guid? excludedCriterionId)
    {
        if (!isActive)
        {
            return;
        }

        var total = existingCriteria
            .Where(criterion => criterion.IsActive && criterion.Id != excludedCriterionId)
            .Sum(criterion => criterion.Weight);

        if (total + weight > SelectionCriteriaRules.RequiredActiveWeightTotal)
        {
            throw new DomainException(
                $"Active selection criteria weights cannot exceed {SelectionCriteriaRules.RequiredActiveWeightTotal}%.");
        }
    }
}
