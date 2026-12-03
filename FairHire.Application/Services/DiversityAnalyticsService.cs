using FairHire.Application.Common.Exceptions;
using FairHire.Application.Common.Pagination;
using FairHire.Application.Common.Validation;
using FairHire.Application.DTOs.DiversityAnalytics;
using FairHire.Application.Interfaces.Repositories;
using FairHire.Application.Interfaces.Services;
using FairHire.Domain.Entities;
using FairHire.Domain.Enums;
using FluentValidation;
using ApplicationEntity = FairHire.Domain.Entities.Application;

namespace FairHire.Application.Services;

public sealed class DiversityAnalyticsService : IDiversityAnalyticsService
{
    public const int MinimumGroupSize = 5;
    private const string SuppressionDisclaimer =
        "Aggregated indicators are shown only for groups with at least five consenting candidates. Statistical differences do not by themselves prove discrimination.";
    private const string FunnelDisclaimer =
        "Funnel indicators are aggregated. Suppressed groups are omitted and no individual survey responses are exposed.";

    private static readonly (string Dimension, Func<DiversitySurvey, string?> Selector)[] Dimensions =
    [
        ("Gender", survey => survey.Gender),
        ("RaceOrEthnicity", survey => survey.RaceOrEthnicity),
        ("DisabilityStatus", survey => survey.DisabilityStatus)
    ];

    private static readonly ApplicationStage[] FunnelOrder =
    [
        ApplicationStage.Applied,
        ApplicationStage.Screening,
        ApplicationStage.Interview,
        ApplicationStage.Assessment,
        ApplicationStage.FinalReview,
        ApplicationStage.Hired
    ];

    private readonly IJobRepository _jobRepository;
    private readonly IApplicationRepository _applicationRepository;
    private readonly IDiversitySurveyRepository _diversitySurveyRepository;
    private readonly IValidator<DiversityMetricsRequest> _validator;
    private readonly IValidator<DiversityReportRequest> _reportValidator;

    public DiversityAnalyticsService(
        IJobRepository jobRepository,
        IApplicationRepository applicationRepository,
        IDiversitySurveyRepository diversitySurveyRepository,
        IValidator<DiversityMetricsRequest> validator,
        IValidator<DiversityReportRequest> reportValidator)
    {
        ArgumentNullException.ThrowIfNull(jobRepository);
        ArgumentNullException.ThrowIfNull(applicationRepository);
        ArgumentNullException.ThrowIfNull(diversitySurveyRepository);
        ArgumentNullException.ThrowIfNull(validator);
        ArgumentNullException.ThrowIfNull(reportValidator);

        _jobRepository = jobRepository;
        _applicationRepository = applicationRepository;
        _diversitySurveyRepository = diversitySurveyRepository;
        _validator = validator;
        _reportValidator = reportValidator;
    }

    public Task<IReadOnlyDictionary<string, double>> GetFunnelDiversityMetricsAsync(
        Guid jobId,
        CancellationToken cancellationToken = default)
    {
        return GetFunnelDiversityMetricsAsync(new DiversityMetricsRequest(jobId), cancellationToken);
    }

    public async Task<IReadOnlyDictionary<string, double>> GetFunnelDiversityMetricsAsync(
        DiversityMetricsRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        await _validator.EnsureValidAsync(request, cancellationToken);

        if (!await _jobRepository.ExistsAsync(request.JobId, cancellationToken))
        {
            throw new NotFoundException("Job", request.JobId);
        }

        var applications = await _applicationRepository.GetByJobIdAsync(request.JobId, cancellationToken);

        return await BuildDiversityMetricsAsync(applications, cancellationToken);
    }

    public async Task<DiversityFunnelReportDto> GetFunnelReportAsync(
        Guid? jobId,
        CancellationToken cancellationToken = default)
    {
        if (jobId.HasValue && !await _jobRepository.ExistsAsync(jobId.Value, cancellationToken))
        {
            throw new NotFoundException("Job", jobId.Value);
        }

        var applications = jobId.HasValue
            ? await _applicationRepository.GetByJobIdAsync(jobId.Value, cancellationToken)
            : await _applicationRepository.GetAllAsync(cancellationToken);

        var candidatesByStage = Enum.GetValues<ApplicationStage>()
            .ToDictionary(
                stage => stage.ToString(),
                stage => applications
                    .Where(application => application.CurrentStage == stage)
                    .Select(application => application.CandidateId)
                    .Distinct()
                    .Count(),
                StringComparer.OrdinalIgnoreCase);

        var conversionRates = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);

        for (var index = 1; index < FunnelOrder.Length; index++)
        {
            var previous = FunnelOrder[index - 1];
            var current = FunnelOrder[index];
            var previousCount = candidatesByStage[previous.ToString()];
            var currentCount = candidatesByStage[current.ToString()];

            conversionRates[$"{previous}->{current}"] = previousCount == 0
                ? 0
                : Math.Round(currentCount * 100d / previousCount, 2, MidpointRounding.AwayFromZero);
        }

        var metrics = await BuildDiversityMetricsAsync(applications, cancellationToken);

        return new DiversityFunnelReportDto(
            jobId,
            applications.Count,
            candidatesByStage,
            conversionRates,
            metrics,
            true,
            MinimumGroupSize,
            FunnelDisclaimer);
    }

    public async Task<DiversityComparisonDto> GetComparisonAsync(
        Guid jobId,
        CancellationToken cancellationToken = default)
    {
        var metrics = await GetFunnelDiversityMetricsAsync(jobId, cancellationToken);

        return new DiversityComparisonDto(
            jobId,
            metrics,
            true,
            MinimumGroupSize,
            SuppressionDisclaimer);
    }

    public async Task<PagedResult<DiversityMetricEntryDto>> GetReportAsync(
        DiversityReportRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        await _reportValidator.EnsureValidAsync(request, cancellationToken);

        if (!await _jobRepository.ExistsAsync(request.JobId, cancellationToken))
        {
            throw new NotFoundException("Job", request.JobId);
        }

        var metrics = await GetFunnelDiversityMetricsAsync(request.JobId, cancellationToken);

        var entries = metrics
            .Select(pair => ParseMetric(pair.Key, pair.Value))
            .Where(entry => request.Stage is null || entry.Stage == request.Stage.Value.ToString())
            .OrderBy(entry => entry.Stage)
            .ThenBy(entry => entry.Dimension)
            .ThenBy(entry => entry.Group)
            .ToArray();

        var pagination = new PaginationRequest
        {
            Page = request.Page,
            PageSize = request.PageSize
        };

        var items = entries
            .Skip(pagination.Skip)
            .Take(pagination.PageSize)
            .ToArray();

        return new PagedResult<DiversityMetricEntryDto>(
            items,
            pagination.Page,
            pagination.PageSize,
            entries.Length);
    }

    private async Task<IReadOnlyDictionary<string, double>> BuildDiversityMetricsAsync(
        IReadOnlyList<ApplicationEntity> applications,
        CancellationToken cancellationToken)
    {
        if (applications.Count == 0)
        {
            return new Dictionary<string, double>();
        }

        var candidateIds = applications
            .Select(application => application.CandidateId)
            .Distinct()
            .ToArray();

        var surveys = await _diversitySurveyRepository.GetByCandidateIdsAsync(candidateIds, cancellationToken);

        var surveysByCandidate = surveys
            .Where(survey => survey.ConsentRecorded)
            .GroupBy(survey => survey.CandidateId)
            .ToDictionary(group => group.Key, group => group.First());

        var metrics = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);

        foreach (var stage in Enum.GetValues<ApplicationStage>())
        {
            var stageApplications = applications
                .Where(application => application.CurrentStage == stage)
                .ToArray();

            var consentedApplications = stageApplications
                .Where(application => surveysByCandidate.ContainsKey(application.CandidateId))
                .ToArray();

            if (consentedApplications.Length < MinimumGroupSize)
            {
                continue;
            }

            foreach (var dimension in Dimensions)
            {
                var groups = consentedApplications
                    .Select(application => NormalizeGroup(
                        dimension.Selector(surveysByCandidate[application.CandidateId])))
                    .GroupBy(value => value, StringComparer.OrdinalIgnoreCase)
                    .ToArray();

                foreach (var group in groups)
                {
                    if (group.Count() < MinimumGroupSize)
                    {
                        continue;
                    }

                    var percentage = Math.Round(
                        group.Count() * 100d / consentedApplications.Length,
                        2,
                        MidpointRounding.AwayFromZero);

                    metrics[$"{stage}:{dimension.Dimension}:{group.Key}"] = percentage;
                }
            }
        }

        return metrics;
    }

    private static DiversityMetricEntryDto ParseMetric(string key, double percentage)
    {
        var parts = key.Split(':', 3);
        return parts.Length == 3
            ? new DiversityMetricEntryDto(parts[0], parts[1], parts[2], percentage)
            : new DiversityMetricEntryDto(key, "Unknown", "Unknown", percentage);
    }

    private static string NormalizeGroup(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? "Not informed" : value.Trim();
    }
}

