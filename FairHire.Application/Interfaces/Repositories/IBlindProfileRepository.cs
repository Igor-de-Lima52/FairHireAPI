using FairHire.Application.Common.Pagination;
using FairHire.Domain.Entities;
using FairHire.Domain.Enums;

namespace FairHire.Application.Interfaces.Repositories;

public interface IBlindProfileRepository
{
    Task<BlindProfile?> GetByApplicationIdAsync(
        Guid applicationId,
        CancellationToken cancellationToken = default);

    Task<BlindProfile?> GetByApplicationIdWithDetailsAsync(
        Guid applicationId,
        CancellationToken cancellationToken = default);

    Task<BlindProfile?> GetByAnonymousCodeAsync(
        string anonymousCandidateCode,
        CancellationToken cancellationToken = default);

    Task<bool> AnonymousCodeExistsAsync(
        string anonymousCandidateCode,
        CancellationToken cancellationToken = default);

    Task<PagedResult<BlindProfile>> GetPagedAsync(
        PaginationRequest pagination,
        EvaluationStatus? evaluationStatus,
        CancellationToken cancellationToken = default);

    Task AddAsync(BlindProfile blindProfile, CancellationToken cancellationToken = default);
}
