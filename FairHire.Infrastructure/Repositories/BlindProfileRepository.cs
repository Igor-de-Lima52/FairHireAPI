using FairHire.Application.Common.Pagination;
using FairHire.Application.Interfaces.Repositories;
using FairHire.Domain.Entities;
using FairHire.Domain.Enums;
using FairHire.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace FairHire.Infrastructure.Repositories;

public sealed class BlindProfileRepository : IBlindProfileRepository
{
    private readonly FairHireDbContext _context;

    public BlindProfileRepository(FairHireDbContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        _context = context;
    }

    public Task<BlindProfile?> GetByApplicationIdAsync(
        Guid applicationId,
        CancellationToken cancellationToken = default)
    {
        return _context.BlindProfiles
            .AsNoTracking()
            .SingleOrDefaultAsync(profile => profile.ApplicationId == applicationId, cancellationToken);
    }

    public Task<BlindProfile?> GetByApplicationIdWithDetailsAsync(
        Guid applicationId,
        CancellationToken cancellationToken = default)
    {
        return _context.BlindProfiles
            .AsNoTracking()
            .Include(profile => profile.Skills)
            .Include(profile => profile.Certifications)
            .Include(profile => profile.Languages)
            .SingleOrDefaultAsync(profile => profile.ApplicationId == applicationId, cancellationToken);
    }

    public Task<BlindProfile?> GetByAnonymousCodeAsync(
        string anonymousCandidateCode,
        CancellationToken cancellationToken = default)
    {
        var code = NormalizeCode(anonymousCandidateCode);

        return _context.BlindProfiles
            .AsNoTracking()
            .SingleOrDefaultAsync(
                profile => profile.AnonymousCandidateCode == code,
                cancellationToken);
    }

    public Task<bool> AnonymousCodeExistsAsync(
        string anonymousCandidateCode,
        CancellationToken cancellationToken = default)
    {
        var code = NormalizeCode(anonymousCandidateCode);

        return _context.BlindProfiles
            .AsNoTracking()
            .AnyAsync(profile => profile.AnonymousCandidateCode == code, cancellationToken);
    }

    public async Task<PagedResult<BlindProfile>> GetPagedAsync(
        PaginationRequest pagination,
        EvaluationStatus? evaluationStatus,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(pagination);

        var query = _context.BlindProfiles
            .AsNoTracking()
            .AsQueryable();

        if (evaluationStatus.HasValue)
        {
            query = query.Where(profile => profile.EvaluationStatus == evaluationStatus.Value);
        }

        var totalItems = await query.CountAsync(cancellationToken);

        var items = await query
            .Include(profile => profile.Skills)
            .Include(profile => profile.Certifications)
            .Include(profile => profile.Languages)
            .OrderByDescending(profile => profile.CreatedAt)
            .ThenBy(profile => profile.Id)
            .Skip(pagination.Skip)
            .Take(pagination.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<BlindProfile>(items, pagination.Page, pagination.PageSize, totalItems);
    }

    public Task AddAsync(BlindProfile blindProfile, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(blindProfile);
        _context.BlindProfiles.Add(blindProfile);
        return Task.CompletedTask;
    }

    private static string NormalizeCode(string anonymousCandidateCode)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(anonymousCandidateCode);
        return anonymousCandidateCode.Trim();
    }
}
