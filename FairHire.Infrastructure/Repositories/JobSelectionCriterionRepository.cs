using FairHire.Application.Interfaces.Repositories;
using FairHire.Domain.Entities;
using FairHire.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace FairHire.Infrastructure.Repositories;

public sealed class JobSelectionCriterionRepository : IJobSelectionCriterionRepository
{
    private readonly FairHireDbContext _context;

    public JobSelectionCriterionRepository(FairHireDbContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        _context = context;
    }

    public Task<JobSelectionCriterion?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return _context.JobSelectionCriteria
            .SingleOrDefaultAsync(criterion => criterion.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<JobSelectionCriterion>> GetByJobIdAsync(
        Guid jobId,
        CancellationToken cancellationToken = default)
    {
        return await _context.JobSelectionCriteria
            .AsNoTracking()
            .Where(criterion => criterion.JobId == jobId)
            .OrderBy(criterion => criterion.Name)
            .ThenBy(criterion => criterion.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<JobSelectionCriterion>> GetActiveByJobIdAsync(
        Guid jobId,
        CancellationToken cancellationToken = default)
    {
        return await _context.JobSelectionCriteria
            .AsNoTracking()
            .Where(criterion => criterion.JobId == jobId && criterion.IsActive)
            .OrderBy(criterion => criterion.Name)
            .ThenBy(criterion => criterion.Id)
            .ToListAsync(cancellationToken);
    }

    public Task AddAsync(JobSelectionCriterion criterion, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(criterion);
        _context.JobSelectionCriteria.Add(criterion);
        return Task.CompletedTask;
    }

    public Task AddRangeAsync(
        IReadOnlyCollection<JobSelectionCriterion> criteria,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(criteria);
        _context.JobSelectionCriteria.AddRange(criteria);
        return Task.CompletedTask;
    }
}
