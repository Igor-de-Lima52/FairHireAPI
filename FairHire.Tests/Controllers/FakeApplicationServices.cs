using FairHire.Application.Common.Pagination;
using FairHire.Application.DTOs.BlindScreening;
using FairHire.Application.DTOs.DiversityAnalytics;
using FairHire.Application.DTOs.FairnessAudit;
using FairHire.Application.DTOs.SelectionPipeline;
using FairHire.Application.Interfaces.Services;
using FairHire.Domain.Enums;

namespace FairHire.Tests.Controllers;

internal sealed class FakeBlindScreeningService : IBlindScreeningService
{
    public CreateBlindProfileRequest? LastCreateRequest { get; private set; }
    public BlindProfileCreationResult CreateResult { get; set; } = new(CreateProfile(), true);
    public BlindProfileDto? ProfileResult { get; set; }
    public PaginationRequest? LastPagination { get; private set; }
    public EvaluationStatus? LastEvaluationStatus { get; private set; }
    public PagedResult<BlindProfileDto> ListResult { get; set; } =
        new(Array.Empty<BlindProfileDto>(), 1, 20, 0);
    public SubmitEvaluationRequest? LastEvaluationRequest { get; private set; }
    public CandidateEvaluationDto EvaluationResult { get; set; } = new(
        Guid.NewGuid(),
        Guid.NewGuid(),
        Guid.NewGuid(),
        80m,
        70m,
        90m,
        85m,
        81m,
        null,
        DateTime.UtcNow);

    public Task<Guid> CreateBlindProfileAsync(Guid applicationId, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Guid.NewGuid());
    }

    public Task<Guid> CreateBlindProfileAsync(CreateBlindProfileRequest request, CancellationToken cancellationToken = default)
    {
        LastCreateRequest = request;
        return Task.FromResult(CreateResult.Profile.Id);
    }

    public Task<BlindProfileCreationResult> CreateBlindProfileWithResultAsync(
        CreateBlindProfileRequest request,
        CancellationToken cancellationToken = default)
    {
        LastCreateRequest = request;
        return Task.FromResult(CreateResult);
    }

    public Task<BlindProfileDto?> GetBlindProfileAsync(Guid applicationId, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(ProfileResult);
    }

    public Task<PagedResult<BlindProfileDto>> ListBlindProfilesAsync(
        PaginationRequest pagination,
        EvaluationStatus? evaluationStatus,
        CancellationToken cancellationToken = default)
    {
        LastPagination = pagination;
        LastEvaluationStatus = evaluationStatus;
        return Task.FromResult(ListResult);
    }

    public Task<CandidateEvaluationDto> SubmitEvaluationAsync(
        SubmitEvaluationRequest request,
        CancellationToken cancellationToken = default)
    {
        LastEvaluationRequest = request;
        return Task.FromResult(EvaluationResult);
    }

    internal static BlindProfileDto CreateProfile(Guid? applicationId = null)
    {
        return new BlindProfileDto(
            Guid.NewGuid(),
            applicationId ?? Guid.NewGuid(),
            "AC-1234",
            "Computer Science",
            5,
            "Summary",
            EvaluationStatus.Pending,
            DateTime.UtcNow,
            Array.Empty<BlindProfileSkillDto>(),
            Array.Empty<BlindProfileCertificationDto>(),
            Array.Empty<BlindProfileLanguageDto>());
    }
}

internal sealed class FakeSelectionPipelineService : ISelectionPipelineService
{
    public AdvanceApplicationStageRequest? LastAdvanceRequest { get; private set; }
    public PipelineEventDto AdvanceResult { get; set; } = new(
        Guid.NewGuid(),
        Guid.NewGuid(),
        ApplicationStage.Applied,
        ApplicationStage.Screening,
        Guid.NewGuid(),
        null,
        null,
        DateTime.UtcNow);
    public IReadOnlyCollection<PipelineEventDto> HistoryResult { get; set; } = Array.Empty<PipelineEventDto>();
    public PipelineListRequest? LastListRequest { get; private set; }
    public PagedResult<ApplicationSummaryDto> ListResult { get; set; } =
        new(Array.Empty<ApplicationSummaryDto>(), 1, 20, 0);
    public PipelineMetricsDto MetricsResult { get; set; } = new(
        0,
        0,
        0,
        0,
        new Dictionary<string, int>(),
        new Dictionary<string, double>());

    public Task<PipelineEventDto> AdvanceStageAsync(
        Guid applicationId,
        ApplicationStage newStage,
        Guid changedBy,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(AdvanceResult);
    }

    public Task<PipelineEventDto> AdvanceStageAsync(
        AdvanceApplicationStageRequest request,
        CancellationToken cancellationToken = default)
    {
        LastAdvanceRequest = request;
        return Task.FromResult(AdvanceResult);
    }

    public Task<IReadOnlyCollection<PipelineEventDto>> GetPipelineHistoryAsync(
        Guid applicationId,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(HistoryResult);
    }

    public Task<PagedResult<ApplicationSummaryDto>> GetPipelineAsync(
        PipelineListRequest request,
        CancellationToken cancellationToken = default)
    {
        LastListRequest = request;
        return Task.FromResult(ListResult);
    }

    public Task<PipelineMetricsDto> GetPipelineMetricsAsync(CancellationToken cancellationToken = default)
    {
        return Task.FromResult(MetricsResult);
    }
}

internal sealed class FakeDiversityAnalyticsService : IDiversityAnalyticsService
{
    public Guid? LastFunnelJobId { get; private set; }
    public DiversityFunnelReportDto FunnelResult { get; set; } = new(
        null,
        0,
        new Dictionary<string, int>(),
        new Dictionary<string, double>(),
        new Dictionary<string, double>(),
        false,
        5,
        "Disclaimer");
    public Guid? LastComparisonJobId { get; private set; }
    public DiversityComparisonDto ComparisonResult { get; set; } = new(
        Guid.NewGuid(),
        new Dictionary<string, double>(),
        false,
        5,
        "Disclaimer");
    public DiversityReportRequest? LastReportRequest { get; private set; }
    public PagedResult<DiversityMetricEntryDto> ReportResult { get; set; } =
        new(Array.Empty<DiversityMetricEntryDto>(), 1, 20, 0);

    public Task<IReadOnlyDictionary<string, double>> GetFunnelDiversityMetricsAsync(
        Guid jobId,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult<IReadOnlyDictionary<string, double>>(new Dictionary<string, double>());
    }

    public Task<IReadOnlyDictionary<string, double>> GetFunnelDiversityMetricsAsync(
        DiversityMetricsRequest request,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult<IReadOnlyDictionary<string, double>>(new Dictionary<string, double>());
    }

    public Task<DiversityFunnelReportDto> GetFunnelReportAsync(
        Guid? jobId,
        CancellationToken cancellationToken = default)
    {
        LastFunnelJobId = jobId;
        return Task.FromResult(FunnelResult);
    }

    public Task<DiversityComparisonDto> GetComparisonAsync(
        Guid jobId,
        CancellationToken cancellationToken = default)
    {
        LastComparisonJobId = jobId;
        return Task.FromResult(ComparisonResult);
    }

    public Task<PagedResult<DiversityMetricEntryDto>> GetReportAsync(
        DiversityReportRequest request,
        CancellationToken cancellationToken = default)
    {
        LastReportRequest = request;
        return Task.FromResult(ReportResult);
    }
}

internal sealed class FakeFairnessAuditService : IFairnessAuditService
{
    public Guid? LastAuditJobId { get; private set; }
    public IReadOnlyCollection<string> AuditResult { get; set; } = Array.Empty<string>();
    public CreateSelectionCriterionRequest? LastCreateRequest { get; private set; }
    public SelectionCriterionDto CreateResult { get; set; } = CreateCriterion();
    public Guid? LastGetCriteriaJobId { get; private set; }
    public IReadOnlyCollection<SelectionCriterionDto> CriteriaResult { get; set; } =
        Array.Empty<SelectionCriterionDto>();
    public UpdateSelectionCriterionRequest? LastUpdateRequest { get; private set; }
    public SelectionCriterionDto UpdateResult { get; set; } = CreateCriterion();
    public Guid? LastDisparityJobId { get; private set; }
    public DisparityIndicatorsDto DisparityResult { get; set; } = new(
        Guid.NewGuid(),
        Array.Empty<string>(),
        "Disclaimer");
    public AuditLogQuery? LastAuditLogQuery { get; private set; }
    public PagedResult<AuditLogDto> AuditLogsResult { get; set; } =
        new(Array.Empty<AuditLogDto>(), 1, 20, 0);

    public Task<IReadOnlyCollection<string>> AuditSelectionCriteriaAsync(
        Guid jobId,
        CancellationToken cancellationToken = default)
    {
        LastAuditJobId = jobId;
        return Task.FromResult(AuditResult);
    }

    public Task<IReadOnlyCollection<string>> AuditSelectionCriteriaAsync(
        FairnessAuditRequest request,
        CancellationToken cancellationToken = default)
    {
        LastAuditJobId = request.JobId;
        return Task.FromResult(AuditResult);
    }

    public Task<SelectionCriterionDto> CreateCriterionAsync(
        CreateSelectionCriterionRequest request,
        CancellationToken cancellationToken = default)
    {
        LastCreateRequest = request;
        return Task.FromResult(CreateResult);
    }

    public Task<IReadOnlyCollection<SelectionCriterionDto>> GetCriteriaAsync(
        Guid jobId,
        CancellationToken cancellationToken = default)
    {
        LastGetCriteriaJobId = jobId;
        return Task.FromResult(CriteriaResult);
    }

    public Task<SelectionCriterionDto> UpdateCriterionAsync(
        UpdateSelectionCriterionRequest request,
        CancellationToken cancellationToken = default)
    {
        LastUpdateRequest = request;
        return Task.FromResult(UpdateResult);
    }

    public Task<DisparityIndicatorsDto> GetDisparityIndicatorsAsync(
        Guid jobId,
        CancellationToken cancellationToken = default)
    {
        LastDisparityJobId = jobId;
        return Task.FromResult(DisparityResult);
    }

    public Task<PagedResult<AuditLogDto>> GetAuditLogsAsync(
        AuditLogQuery query,
        CancellationToken cancellationToken = default)
    {
        LastAuditLogQuery = query;
        return Task.FromResult(AuditLogsResult);
    }

    internal static SelectionCriterionDto CreateCriterion(Guid? jobId = null)
    {
        return new SelectionCriterionDto(
            Guid.NewGuid(),
            jobId ?? Guid.NewGuid(),
            "Technical",
            "Technical depth",
            50m,
            true,
            DateTime.UtcNow,
            null);
    }
}
