using FairHire.Application.Common.Pagination;
using FairHire.Application.Interfaces.Repositories;
using FairHire.Domain.Entities;
using FairHire.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace FairHire.Infrastructure.Repositories;

public sealed class AuditLogRepository : IAuditLogRepository
{
    private readonly FairHireDbContext _context;

    public AuditLogRepository(FairHireDbContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        _context = context;
    }

    public Task AddAsync(AuditLog auditLog, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(auditLog);
        _context.AuditLogs.Add(auditLog);
        return Task.CompletedTask;
    }

    public async Task<PagedResult<AuditLog>> GetByEntityAsync(
        string entityType,
        Guid entityId,
        PaginationRequest pagination,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(entityType);
        ArgumentNullException.ThrowIfNull(pagination);

        var normalizedEntityType = entityType.Trim();

        var query = _context.AuditLogs
            .AsNoTracking()
            .Where(auditLog => auditLog.EntityType == normalizedEntityType && auditLog.EntityId == entityId);

        var totalItems = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(auditLog => auditLog.Timestamp)
            .ThenBy(auditLog => auditLog.Id)
            .Skip(pagination.Skip)
            .Take(pagination.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<AuditLog>(items, pagination.Page, pagination.PageSize, totalItems);
    }

    public async Task<PagedResult<AuditLog>> GetPagedAsync(
        PaginationRequest pagination,
        Guid? actorId,
        string? action,
        string? entityType,
        DateTime? from,
        DateTime? to,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(pagination);

        var query = _context.AuditLogs.AsNoTracking().AsQueryable();

        if (actorId.HasValue)
        {
            query = query.Where(auditLog => auditLog.ActorId == actorId.Value);
        }

        if (!string.IsNullOrWhiteSpace(action))
        {
            var normalizedAction = action.Trim();
            query = query.Where(auditLog => auditLog.Action == normalizedAction);
        }

        if (!string.IsNullOrWhiteSpace(entityType))
        {
            var normalizedEntityType = entityType.Trim();
            query = query.Where(auditLog => auditLog.EntityType == normalizedEntityType);
        }

        if (from.HasValue)
        {
            query = query.Where(auditLog => auditLog.Timestamp >= from.Value);
        }

        if (to.HasValue)
        {
            query = query.Where(auditLog => auditLog.Timestamp <= to.Value);
        }

        var totalItems = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(auditLog => auditLog.Timestamp)
            .ThenBy(auditLog => auditLog.Id)
            .Skip(pagination.Skip)
            .Take(pagination.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<AuditLog>(items, pagination.Page, pagination.PageSize, totalItems);
    }
}
