using FairHire.Application.Interfaces.Repositories;
using FairHire.Domain.Entities;
using FairHire.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace FairHire.Infrastructure.Repositories;

public sealed class CandidateProfileRepository : ICandidateProfileRepository
{
    private readonly FairHireDbContext _context;

    public CandidateProfileRepository(FairHireDbContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        _context = context;
    }

    public Task<CandidateProfile?> GetByCandidateIdAsync(
        Guid candidateId,
        CancellationToken cancellationToken = default)
    {
        return _context.CandidateProfiles
            .AsNoTracking()
            .SingleOrDefaultAsync(profile => profile.CandidateId == candidateId, cancellationToken);
    }

    public Task<CandidateProfile?> GetByCandidateIdWithDetailsAsync(
        Guid candidateId,
        CancellationToken cancellationToken = default)
    {
        return _context.CandidateProfiles
            .AsNoTracking()
            .Include(profile => profile.Skills)
            .Include(profile => profile.Certifications)
            .Include(profile => profile.Languages)
            .SingleOrDefaultAsync(profile => profile.CandidateId == candidateId, cancellationToken);
    }

    public Task AddAsync(CandidateProfile profile, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(profile);
        _context.CandidateProfiles.Add(profile);
        return Task.CompletedTask;
    }
}
