using FairHire.Application.Common.Pagination;
using FairHire.Application.Interfaces.Repositories;
using FairHire.Domain.Entities;
using FairHire.Domain.Enums;
using FairHire.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace FairHire.Infrastructure.Repositories;

public sealed class JobRepository : IJobRepository
{
    private readonly FairHireDbContext _context;

    public JobRepository(FairHireDbContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        _context = context;
    }

    public Task<Job?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return _context.Jobs
            .AsNoTracking()
            .SingleOrDefaultAsync(job => job.Id == id, cancellationToken);
    }

    public Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return _context.Jobs
            .AsNoTracking()
            .AnyAsync(job => job.Id == id, cancellationToken);
    }

    public async Task<PagedResult<Job>> GetPagedAsync(
        PaginationRequest pagination,
        JobStatus? status,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(pagination);

        var query = _context.Jobs.AsNoTracking();

        if (status.HasValue)
        {
            query = query.Where(job => job.Status == status.Value);
        }

        var totalItems = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(job => job.CreatedAt)
            .ThenBy(job => job.Id)
            .Skip(pagination.Skip)
            .Take(pagination.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<Job>(items, pagination.Page, pagination.PageSize, totalItems);
    }

    public Task AddAsync(Job job, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(job);
        _context.Jobs.Add(job);
        return Task.CompletedTask;
    }
}
