using FairHire.Application.Interfaces.Repositories;
using FairHire.Domain.Entities;
using FairHire.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace FairHire.Infrastructure.Repositories;

public sealed class CandidateRepository : ICandidateRepository
{
    private readonly FairHireDbContext _context;

    public CandidateRepository(FairHireDbContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        _context = context;
    }

    public Task<Candidate?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return _context.Candidates
            .AsNoTracking()
            .SingleOrDefaultAsync(candidate => candidate.Id == id, cancellationToken);
    }

    public Task<Candidate?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        var normalizedEmail = NormalizeEmail(email);

        return _context.Candidates
            .AsNoTracking()
            .SingleOrDefaultAsync(
                candidate => EF.Property<string>(candidate, "NormalizedEmail") == normalizedEmail,
                cancellationToken);
    }

    public Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken = default)
    {
        var normalizedEmail = NormalizeEmail(email);

        return _context.Candidates
            .AsNoTracking()
            .AnyAsync(
                candidate => EF.Property<string>(candidate, "NormalizedEmail") == normalizedEmail,
                cancellationToken);
    }

    public Task AddAsync(Candidate candidate, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(candidate);
        _context.Candidates.Add(candidate);
        return Task.CompletedTask;
    }

    private static string NormalizeEmail(string email)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        return email.Trim().ToUpperInvariant();
    }
}
