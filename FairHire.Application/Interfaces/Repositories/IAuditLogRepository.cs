using FairHire.Application.Common.Pagination;
using FairHire.Domain.Entities;

namespace FairHire.Application.Interfaces.Repositories;

public interface IAuditLogRepository
{
    Task AddAsync(AuditLog auditLog, CancellationToken cancellationToken = default);

    Task<PagedResult<AuditLog>> GetByEntityAsync(
        string entityType,
        Guid entityId,
        PaginationRequest pagination,
        CancellationToken cancellationToken = default);

    Task<PagedResult<AuditLog>> GetPagedAsync(
        PaginationRequest pagination,
        Guid? actorId,
        string? action,
        string? entityType,
        DateTime? from,
        DateTime? to,
        CancellationToken cancellationToken = default);
}
