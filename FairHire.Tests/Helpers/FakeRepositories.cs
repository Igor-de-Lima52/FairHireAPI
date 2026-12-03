using FairHire.Application.Common.Pagination;
using FairHire.Application.Interfaces.Repositories;
using FairHire.Domain.Entities;
using FairHire.Domain.Enums;
using ApplicationEntity = FairHire.Domain.Entities.Application;

namespace FairHire.Tests.Helpers;

public sealed class FakeUnitOfWork : IUnitOfWork
{
    public int SaveChangesCount { get; private set; }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        SaveChangesCount++;
        return Task.FromResult(1);
    }
}

public sealed class FakeJobRepository : IJobRepository
{
    public List<Job> Jobs { get; } = [];

    public Task<Job?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Jobs.SingleOrDefault(job => job.Id == id));
    }

    public Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Jobs.Any(job => job.Id == id));
    }

    public Task<PagedResult<Job>> GetPagedAsync(
        PaginationRequest pagination,
        JobStatus? status,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(pagination);

        var query = Jobs.AsQueryable();

        if (status.HasValue)
        {
            query = query.Where(job => job.Status == status.Value);
        }

        var total = query.Count();
        var items = query
            .OrderByDescending(job => job.CreatedAt)
            .ThenBy(job => job.Id)
            .Skip(pagination.Skip)
            .Take(pagination.PageSize)
            .ToArray();

        return Task.FromResult(new PagedResult<Job>(items, pagination.Page, pagination.PageSize, total));
    }

    public Task AddAsync(Job job, CancellationToken cancellationToken = default)
    {
        Jobs.Add(job);
        return Task.CompletedTask;
    }
}

public sealed class FakeCandidateRepository : ICandidateRepository
{
    public List<Candidate> Candidates { get; } = [];

    public Task<Candidate?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Candidates.SingleOrDefault(candidate => candidate.Id == id));
    }

    public Task<Candidate?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Candidates.SingleOrDefault(
            candidate => string.Equals(candidate.Email, email, StringComparison.OrdinalIgnoreCase)));
    }

    public Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Candidates.Any(
            candidate => string.Equals(candidate.Email, email, StringComparison.OrdinalIgnoreCase)));
    }

    public Task AddAsync(Candidate candidate, CancellationToken cancellationToken = default)
    {
        Candidates.Add(candidate);
        return Task.CompletedTask;
    }
}

public sealed class FakeCandidateProfileRepository : ICandidateProfileRepository
{
    public List<CandidateProfile> Profiles { get; } = [];

    public Task<CandidateProfile?> GetByCandidateIdAsync(
        Guid candidateId,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Profiles.SingleOrDefault(profile => profile.CandidateId == candidateId));
    }

    public Task<CandidateProfile?> GetByCandidateIdWithDetailsAsync(
        Guid candidateId,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Profiles.SingleOrDefault(profile => profile.CandidateId == candidateId));
    }

    public Task AddAsync(CandidateProfile profile, CancellationToken cancellationToken = default)
    {
        Profiles.Add(profile);
        return Task.CompletedTask;
    }
}

public sealed class FakeCandidateEvaluationRepository : ICandidateEvaluationRepository
{
    public List<CandidateEvaluation> Evaluations { get; } = [];

    public Task<IReadOnlyList<CandidateEvaluation>> GetByApplicationIdAsync(
        Guid applicationId,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<CandidateEvaluation> evaluations = Evaluations
            .Where(evaluation => evaluation.ApplicationId == applicationId)
            .OrderBy(evaluation => evaluation.CreatedAt)
            .ThenBy(evaluation => evaluation.Id)
            .ToArray();

        return Task.FromResult(evaluations);
    }

    public Task AddAsync(CandidateEvaluation evaluation, CancellationToken cancellationToken = default)
    {
        Evaluations.Add(evaluation);
        return Task.CompletedTask;
    }
}

public sealed class FakeBlindProfileRepository : IBlindProfileRepository
{
    public List<BlindProfile> Profiles { get; } = [];

    public int AnonymousCodeExistsCalls { get; private set; }

    public int FailAnonymousCodeChecksBeforeSuccess { get; set; }

    public Task<BlindProfile?> GetByApplicationIdAsync(
        Guid applicationId,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Profiles.SingleOrDefault(profile => profile.ApplicationId == applicationId));
    }

    public Task<BlindProfile?> GetByApplicationIdWithDetailsAsync(
        Guid applicationId,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Profiles.SingleOrDefault(profile => profile.ApplicationId == applicationId));
    }

    public Task<BlindProfile?> GetByAnonymousCodeAsync(
        string anonymousCandidateCode,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Profiles.SingleOrDefault(
            profile => profile.AnonymousCandidateCode == anonymousCandidateCode));
    }

    public Task<bool> AnonymousCodeExistsAsync(
        string anonymousCandidateCode,
        CancellationToken cancellationToken = default)
    {
        AnonymousCodeExistsCalls++;

        var failsBeforeSuccess = AnonymousCodeExistsCalls <= FailAnonymousCodeChecksBeforeSuccess;
        var exists = Profiles.Any(profile => profile.AnonymousCandidateCode == anonymousCandidateCode);

        return Task.FromResult(failsBeforeSuccess || exists);
    }

    public Task<PagedResult<BlindProfile>> GetPagedAsync(
        PaginationRequest pagination,
        EvaluationStatus? evaluationStatus,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(pagination);

        var query = Profiles.AsEnumerable();

        if (evaluationStatus.HasValue)
        {
            query = query.Where(profile => profile.EvaluationStatus == evaluationStatus.Value);
        }

        var items = query
            .OrderByDescending(profile => profile.CreatedAt)
            .ThenBy(profile => profile.Id)
            .Skip(pagination.Skip)
            .Take(pagination.PageSize)
            .ToArray();

        return Task.FromResult(new PagedResult<BlindProfile>(
            items,
            pagination.Page,
            pagination.PageSize,
            query.Count()));
    }

    public Task AddAsync(BlindProfile blindProfile, CancellationToken cancellationToken = default)
    {
        Profiles.Add(blindProfile);
        return Task.CompletedTask;
    }
}

public sealed class FakePipelineEventRepository : IPipelineEventRepository
{
    public List<PipelineEvent> Events { get; } = [];

    public Task<IReadOnlyList<PipelineEvent>> GetByApplicationIdAsync(
        Guid applicationId,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<PipelineEvent> events = Events
            .Where(pipelineEvent => pipelineEvent.ApplicationId == applicationId)
            .OrderBy(pipelineEvent => pipelineEvent.CreatedAt)
            .ThenBy(pipelineEvent => pipelineEvent.Id)
            .ToArray();

        return Task.FromResult(events);
    }

    public Task AddAsync(PipelineEvent pipelineEvent, CancellationToken cancellationToken = default)
    {
        Events.Add(pipelineEvent);
        return Task.CompletedTask;
    }
}

public sealed class FakeAuditLogRepository : IAuditLogRepository
{
    public List<AuditLog> AuditLogs { get; } = [];

    public Task AddAsync(AuditLog auditLog, CancellationToken cancellationToken = default)
    {
        AuditLogs.Add(auditLog);
        return Task.CompletedTask;
    }

    public Task<PagedResult<AuditLog>> GetByEntityAsync(
        string entityType,
        Guid entityId,
        PaginationRequest pagination,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(pagination);

        var query = AuditLogs
            .Where(auditLog => auditLog.EntityType == entityType && auditLog.EntityId == entityId)
            .ToArray();

        var items = query
            .OrderByDescending(auditLog => auditLog.Timestamp)
            .ThenBy(auditLog => auditLog.Id)
            .Skip(pagination.Skip)
            .Take(pagination.PageSize)
            .ToArray();

        return Task.FromResult(new PagedResult<AuditLog>(items, pagination.Page, pagination.PageSize, query.Length));
    }

    public Task<PagedResult<AuditLog>> GetPagedAsync(
        PaginationRequest pagination,
        Guid? actorId,
        string? action,
        string? entityType,
        DateTime? from,
        DateTime? to,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(pagination);

        var query = AuditLogs.AsEnumerable();

        if (actorId.HasValue)
        {
            query = query.Where(auditLog => auditLog.ActorId == actorId.Value);
        }

        if (!string.IsNullOrWhiteSpace(action))
        {
            query = query.Where(auditLog => auditLog.Action == action.Trim());
        }

        if (!string.IsNullOrWhiteSpace(entityType))
        {
            query = query.Where(auditLog => auditLog.EntityType == entityType.Trim());
        }

        if (from.HasValue)
        {
            query = query.Where(auditLog => auditLog.Timestamp >= from.Value);
        }

        if (to.HasValue)
        {
            query = query.Where(auditLog => auditLog.Timestamp <= to.Value);
        }

        var items = query
            .OrderByDescending(auditLog => auditLog.Timestamp)
            .ThenBy(auditLog => auditLog.Id)
            .Skip(pagination.Skip)
            .Take(pagination.PageSize)
            .ToArray();

        return Task.FromResult(new PagedResult<AuditLog>(
            items,
            pagination.Page,
            pagination.PageSize,
            query.Count()));
    }
}

public sealed class FakeJobSelectionCriterionRepository : IJobSelectionCriterionRepository
{
    public List<JobSelectionCriterion> Criteria { get; } = [];

    public Task<JobSelectionCriterion?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Criteria.SingleOrDefault(criterion => criterion.Id == id));
    }

    public Task<IReadOnlyList<JobSelectionCriterion>> GetByJobIdAsync(
        Guid jobId,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<JobSelectionCriterion> criteria = Criteria
            .Where(criterion => criterion.JobId == jobId)
            .OrderBy(criterion => criterion.Name)
            .ThenBy(criterion => criterion.Id)
            .ToArray();

        return Task.FromResult(criteria);
    }

    public Task<IReadOnlyList<JobSelectionCriterion>> GetActiveByJobIdAsync(
        Guid jobId,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<JobSelectionCriterion> criteria = Criteria
            .Where(criterion => criterion.JobId == jobId && criterion.IsActive)
            .OrderBy(criterion => criterion.Name)
            .ThenBy(criterion => criterion.Id)
            .ToArray();

        return Task.FromResult(criteria);
    }

    public Task AddAsync(JobSelectionCriterion criterion, CancellationToken cancellationToken = default)
    {
        Criteria.Add(criterion);
        return Task.CompletedTask;
    }

    public Task AddRangeAsync(
        IReadOnlyCollection<JobSelectionCriterion> criteria,
        CancellationToken cancellationToken = default)
    {
        Criteria.AddRange(criteria);
        return Task.CompletedTask;
    }
}

public sealed class FakeDiversitySurveyRepository : IDiversitySurveyRepository
{
    public List<DiversitySurvey> Surveys { get; } = [];

    public Task<DiversitySurvey?> GetByCandidateIdAsync(
        Guid candidateId,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Surveys.SingleOrDefault(survey => survey.CandidateId == candidateId));
    }

    public Task<IReadOnlyList<DiversitySurvey>> GetByCandidateIdsAsync(
        IReadOnlyCollection<Guid> candidateIds,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<DiversitySurvey> surveys = Surveys
            .Where(survey => candidateIds.Contains(survey.CandidateId))
            .ToArray();

        return Task.FromResult(surveys);
    }

    public Task AddAsync(DiversitySurvey survey, CancellationToken cancellationToken = default)
    {
        Surveys.Add(survey);
        return Task.CompletedTask;
    }
}

public sealed class FakeApplicationRepository : IApplicationRepository
{
    public List<ApplicationEntity> Applications { get; } = [];

    public Task<ApplicationEntity?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Applications.SingleOrDefault(application => application.Id == id));
    }

    public Task<ApplicationEntity?> GetByIdForUpdateAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Applications.SingleOrDefault(application => application.Id == id));
    }

    public Task<IReadOnlyList<ApplicationEntity>> GetByJobIdAsync(
        Guid jobId,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<ApplicationEntity> applications = Applications
            .Where(application => application.JobId == jobId)
            .OrderBy(application => application.AppliedAt)
            .ThenBy(application => application.Id)
            .ToArray();

        return Task.FromResult(applications);
    }

    public Task<IReadOnlyList<ApplicationEntity>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        IReadOnlyList<ApplicationEntity> applications = Applications
            .OrderBy(application => application.AppliedAt)
            .ThenBy(application => application.Id)
            .ToArray();

        return Task.FromResult(applications);
    }

    public Task<ApplicationEntity?> GetByCandidateAndJobAsync(
        Guid candidateId,
        Guid jobId,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Applications
            .Where(application => application.CandidateId == candidateId && application.JobId == jobId)
            .OrderByDescending(application => application.AppliedAt)
            .FirstOrDefault());
    }

    public Task<ApplicationEntity?> GetWithPipelineEventsAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Applications.SingleOrDefault(application => application.Id == id));
    }

    public Task<PagedResult<ApplicationEntity>> GetPagedByJobAsync(
        Guid jobId,
        PaginationRequest pagination,
        ApplicationStage? stage,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(pagination);

        var query = Applications.Where(application => application.JobId == jobId);

        if (stage.HasValue)
        {
            query = query.Where(application => application.CurrentStage == stage.Value);
        }

        var items = query
            .OrderByDescending(application => application.AppliedAt)
            .ThenBy(application => application.Id)
            .Skip(pagination.Skip)
            .Take(pagination.PageSize)
            .ToArray();

        return Task.FromResult(new PagedResult<ApplicationEntity>(
            items,
            pagination.Page,
            pagination.PageSize,
            query.Count()));
    }

    public Task<PagedResult<ApplicationEntity>> GetPagedAsync(
        PaginationRequest pagination,
        ApplicationStage? stage,
        ApplicationStatus? status,
        Guid? jobId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(pagination);

        var query = Applications.AsEnumerable();

        if (stage.HasValue)
        {
            query = query.Where(application => application.CurrentStage == stage.Value);
        }

        if (status.HasValue)
        {
            query = query.Where(application => application.Status == status.Value);
        }

        if (jobId.HasValue)
        {
            query = query.Where(application => application.JobId == jobId.Value);
        }

        var items = query
            .OrderByDescending(application => application.AppliedAt)
            .ThenBy(application => application.Id)
            .Skip(pagination.Skip)
            .Take(pagination.PageSize)
            .ToArray();

        return Task.FromResult(new PagedResult<ApplicationEntity>(
            items,
            pagination.Page,
            pagination.PageSize,
            query.Count()));
    }

    public Task<PagedResult<ApplicationEntity>> GetPagedByCandidateAsync(
        Guid candidateId,
        PaginationRequest pagination,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(pagination);

        var query = Applications.Where(application => application.CandidateId == candidateId);

        var items = query
            .OrderByDescending(application => application.AppliedAt)
            .ThenBy(application => application.Id)
            .Skip(pagination.Skip)
            .Take(pagination.PageSize)
            .ToArray();

        return Task.FromResult(new PagedResult<ApplicationEntity>(
            items,
            pagination.Page,
            pagination.PageSize,
            query.Count()));
    }

    public Task AddAsync(ApplicationEntity application, CancellationToken cancellationToken = default)
    {
        Applications.Add(application);
        return Task.CompletedTask;
    }
}

