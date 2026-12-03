using FairHire.Application.Common.Exceptions;
using FairHire.Application.Common.Pagination;
using FairHire.Application.Common.Validation;
using FairHire.Application.DTOs.SelectionPipeline;
using FairHire.Application.Interfaces.Repositories;
using FairHire.Application.Interfaces.Services;
using FairHire.Application.Mapping;
using FairHire.Domain.Entities;
using FairHire.Domain.Enums;
using FluentValidation;

namespace FairHire.Application.Services;

public sealed class SelectionPipelineService : ISelectionPipelineService
{
    private static readonly ApplicationStage[] FunnelOrder =
    [
        ApplicationStage.Applied,
        ApplicationStage.Screening,
        ApplicationStage.Interview,
        ApplicationStage.Assessment,
        ApplicationStage.FinalReview,
        ApplicationStage.Hired
    ];

    private readonly IApplicationRepository _applicationRepository;
    private readonly IPipelineEventRepository _pipelineEventRepository;
    private readonly IAuditLogRepository _auditLogRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<AdvanceApplicationStageRequest> _validator;

    public SelectionPipelineService(
        IApplicationRepository applicationRepository,
        IPipelineEventRepository pipelineEventRepository,
        IAuditLogRepository auditLogRepository,
        IUnitOfWork unitOfWork,
        IValidator<AdvanceApplicationStageRequest> validator)
    {
        ArgumentNullException.ThrowIfNull(applicationRepository);
        ArgumentNullException.ThrowIfNull(pipelineEventRepository);
        ArgumentNullException.ThrowIfNull(auditLogRepository);
        ArgumentNullException.ThrowIfNull(unitOfWork);
        ArgumentNullException.ThrowIfNull(validator);

        _applicationRepository = applicationRepository;
        _pipelineEventRepository = pipelineEventRepository;
        _auditLogRepository = auditLogRepository;
        _unitOfWork = unitOfWork;
        _validator = validator;
    }

    public Task<PipelineEventDto> AdvanceStageAsync(
        Guid applicationId,
        ApplicationStage newStage,
        Guid changedBy,
        CancellationToken cancellationToken = default)
    {
        return AdvanceStageAsync(
            new AdvanceApplicationStageRequest(applicationId, newStage, changedBy),
            cancellationToken);
    }

    public async Task<PipelineEventDto> AdvanceStageAsync(
        AdvanceApplicationStageRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        await _validator.EnsureValidAsync(request, cancellationToken);

        var application = await _applicationRepository.GetByIdForUpdateAsync(request.ApplicationId, cancellationToken);

        if (application is null)
        {
            throw new NotFoundException("Application", request.ApplicationId);
        }

        var previousStage = application.CurrentStage;

        application.AdvanceTo(request.NewStage, request.Reason);

        var pipelineEvent = PipelineEvent.Create(
            application.Id,
            previousStage,
            request.NewStage,
            request.ChangedBy,
            request.Reason,
            request.Notes);

        await _pipelineEventRepository.AddAsync(pipelineEvent, cancellationToken);

        var auditLog = AuditLog.Create(
            request.ChangedBy,
            "ApplicationStageAdvanced",
            "Application",
            application.Id,
            $"{previousStage}->{request.NewStage}");

        await _auditLogRepository.AddAsync(auditLog, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return PipelineEventMapper.ToDto(pipelineEvent);
    }

    public async Task<IReadOnlyCollection<PipelineEventDto>> GetPipelineHistoryAsync(
        Guid applicationId,
        CancellationToken cancellationToken = default)
    {
        var events = await _pipelineEventRepository.GetByApplicationIdAsync(applicationId, cancellationToken);

        return events.Select(PipelineEventMapper.ToDto).ToArray();
    }

    public async Task<PagedResult<ApplicationSummaryDto>> GetPipelineAsync(
        PipelineListRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var pagination = new PaginationRequest
        {
            Page = request.Page,
            PageSize = request.PageSize
        };

        var result = await _applicationRepository.GetPagedAsync(
            pagination,
            request.Stage,
            request.Status,
            request.JobId,
            cancellationToken);

        var items = result.Items.Select(ApplicationSummaryMapper.ToDto).ToArray();

        return new PagedResult<ApplicationSummaryDto>(items, result.Page, result.PageSize, result.TotalItems);
    }

    public async Task<PipelineMetricsDto> GetPipelineMetricsAsync(CancellationToken cancellationToken = default)
    {
        var applications = await _applicationRepository.GetAllAsync(cancellationToken);

        var byStage = Enum.GetValues<ApplicationStage>()
            .ToDictionary(
                stage => stage.ToString(),
                stage => applications.Count(application => application.CurrentStage == stage),
                StringComparer.OrdinalIgnoreCase);

        var conversionRates = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);

        for (var index = 1; index < FunnelOrder.Length; index++)
        {
            var previous = FunnelOrder[index - 1];
            var current = FunnelOrder[index];
            var previousCount = byStage[previous.ToString()];
            var currentCount = byStage[current.ToString()];

            conversionRates[$"{previous}->{current}"] = previousCount == 0
                ? 0
                : Math.Round(currentCount * 100d / previousCount, 2, MidpointRounding.AwayFromZero);
        }

        return new PipelineMetricsDto(
            applications.Count,
            applications.Count(application => application.Status == ApplicationStatus.Active),
            applications.Count(application => application.Status == ApplicationStatus.Hired),
            applications.Count(application => application.Status == ApplicationStatus.Rejected),
            byStage,
            conversionRates);
    }
}
