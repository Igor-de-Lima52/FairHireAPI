using FairHire.Application.Common.Pagination;
using FairHire.Domain.Enums;
using ApplicationEntity = FairHire.Domain.Entities.Application;

namespace FairHire.Application.Interfaces.Repositories;

public interface IApplicationRepository
{
    Task<ApplicationEntity?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<ApplicationEntity?> GetByIdForUpdateAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ApplicationEntity>> GetByJobIdAsync(Guid jobId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ApplicationEntity>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<ApplicationEntity?> GetByCandidateAndJobAsync(
        Guid candidateId,
        Guid jobId,
        CancellationToken cancellationToken = default);

    Task<ApplicationEntity?> GetWithPipelineEventsAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<PagedResult<ApplicationEntity>> GetPagedByJobAsync(
        Guid jobId,
        PaginationRequest pagination,
        ApplicationStage? stage,
        CancellationToken cancellationToken = default);

    Task<PagedResult<ApplicationEntity>> GetPagedAsync(
        PaginationRequest pagination,
        ApplicationStage? stage,
        ApplicationStatus? status,
        Guid? jobId,
        CancellationToken cancellationToken = default);

    Task<PagedResult<ApplicationEntity>> GetPagedByCandidateAsync(
        Guid candidateId,
        PaginationRequest pagination,
        CancellationToken cancellationToken = default);

    Task AddAsync(ApplicationEntity application, CancellationToken cancellationToken = default);
}
