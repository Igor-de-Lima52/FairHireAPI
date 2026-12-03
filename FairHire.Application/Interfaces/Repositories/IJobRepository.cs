using FairHire.Application.Common.Pagination;
using FairHire.Domain.Entities;
using FairHire.Domain.Enums;

namespace FairHire.Application.Interfaces.Repositories;

public interface IJobRepository
{
    Task<Job?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default);

    Task<PagedResult<Job>> GetPagedAsync(
        PaginationRequest pagination,
        JobStatus? status,
        CancellationToken cancellationToken = default);

    Task AddAsync(Job job, CancellationToken cancellationToken = default);
}
