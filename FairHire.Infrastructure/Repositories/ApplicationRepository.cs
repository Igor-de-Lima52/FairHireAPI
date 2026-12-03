using FairHire.Application.Common.Pagination;
using FairHire.Application.Interfaces.Repositories;
using FairHire.Domain.Enums;
using FairHire.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using ApplicationEntity = FairHire.Domain.Entities.Application;

namespace FairHire.Infrastructure.Repositories;

public sealed class ApplicationRepository : IApplicationRepository
{
    private readonly FairHireDbContext _context;

    public ApplicationRepository(FairHireDbContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        _context = context;
    }

    public Task<ApplicationEntity?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return _context.Applications
            .AsNoTracking()
            .SingleOrDefaultAsync(application => application.Id == id, cancellationToken);
    }

    public Task<ApplicationEntity?> GetByIdForUpdateAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return _context.Applications
            .SingleOrDefaultAsync(application => application.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<ApplicationEntity>> GetByJobIdAsync(Guid jobId, CancellationToken cancellationToken = default)
    {
        return await _context.Applications
            .AsNoTracking()
            .Where(application => application.JobId == jobId)
            .OrderBy(application => application.AppliedAt)
            .ThenBy(application => application.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ApplicationEntity>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _context.Applications
            .AsNoTracking()
            .OrderBy(application => application.AppliedAt)
            .ThenBy(application => application.Id)
            .ToListAsync(cancellationToken);
    }

    public Task<ApplicationEntity?> GetByCandidateAndJobAsync(
        Guid candidateId,
        Guid jobId,
        CancellationToken cancellationToken = default)
    {
        return _context.Applications
            .AsNoTracking()
            .Where(application => application.CandidateId == candidateId && application.JobId == jobId)
            .OrderByDescending(application => application.AppliedAt)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public Task<ApplicationEntity?> GetWithPipelineEventsAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return _context.Applications
            .AsNoTracking()
            .Include(application => application.PipelineEvents)
            .SingleOrDefaultAsync(application => application.Id == id, cancellationToken);
    }

    public async Task<PagedResult<ApplicationEntity>> GetPagedByJobAsync(
        Guid jobId,
        PaginationRequest pagination,
        ApplicationStage? stage,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(pagination);

        var query = _context.Applications
            .AsNoTracking()
            .Where(application => application.JobId == jobId);

        if (stage.HasValue)
        {
            query = query.Where(application => application.CurrentStage == stage.Value);
        }

        var totalItems = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(application => application.AppliedAt)
            .ThenBy(application => application.Id)
            .Skip(pagination.Skip)
            .Take(pagination.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<ApplicationEntity>(
            items,
            pagination.Page,
            pagination.PageSize,
            totalItems);
    }

    public async Task<PagedResult<ApplicationEntity>> GetPagedAsync(
        PaginationRequest pagination,
        ApplicationStage? stage,
        ApplicationStatus? status,
        Guid? jobId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(pagination);

        var query = _context.Applications.AsNoTracking().AsQueryable();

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

        var totalItems = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(application => application.AppliedAt)
            .ThenBy(application => application.Id)
            .Skip(pagination.Skip)
            .Take(pagination.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<ApplicationEntity>(
            items,
            pagination.Page,
            pagination.PageSize,
            totalItems);
    }

    public async Task<PagedResult<ApplicationEntity>> GetPagedByCandidateAsync(
        Guid candidateId,
        PaginationRequest pagination,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(pagination);

        var query = _context.Applications
            .AsNoTracking()
            .Where(application => application.CandidateId == candidateId);

        var totalItems = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(application => application.AppliedAt)
            .ThenBy(application => application.Id)
            .Skip(pagination.Skip)
            .Take(pagination.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<ApplicationEntity>(
            items,
            pagination.Page,
            pagination.PageSize,
            totalItems);
    }

    public Task AddAsync(ApplicationEntity application, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(application);
        _context.Applications.Add(application);
        return Task.CompletedTask;
    }
}
