using FairHire.Domain.Entities;

namespace FairHire.Application.Interfaces.Repositories;

public interface IJobSelectionCriterionRepository
{
    Task<JobSelectionCriterion?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<JobSelectionCriterion>> GetByJobIdAsync(
        Guid jobId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<JobSelectionCriterion>> GetActiveByJobIdAsync(
        Guid jobId,
        CancellationToken cancellationToken = default);

    Task AddAsync(JobSelectionCriterion criterion, CancellationToken cancellationToken = default);

    Task AddRangeAsync(
        IReadOnlyCollection<JobSelectionCriterion> criteria,
        CancellationToken cancellationToken = default);
}
