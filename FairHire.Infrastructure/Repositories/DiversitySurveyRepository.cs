using FairHire.Application.Interfaces.Repositories;
using FairHire.Domain.Entities;
using FairHire.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace FairHire.Infrastructure.Repositories;

public sealed class DiversitySurveyRepository : IDiversitySurveyRepository
{
    private readonly FairHireDbContext _context;

    public DiversitySurveyRepository(FairHireDbContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        _context = context;
    }

    public Task<DiversitySurvey?> GetByCandidateIdAsync(
        Guid candidateId,
        CancellationToken cancellationToken = default)
    {
        return _context.DiversitySurveys
            .AsNoTracking()
            .SingleOrDefaultAsync(survey => survey.CandidateId == candidateId, cancellationToken);
    }

    public async Task<IReadOnlyList<DiversitySurvey>> GetByCandidateIdsAsync(
        IReadOnlyCollection<Guid> candidateIds,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(candidateIds);

        if (candidateIds.Count == 0)
        {
            return Array.Empty<DiversitySurvey>();
        }

        var ids = candidateIds.Distinct().ToArray();

        return await _context.DiversitySurveys
            .AsNoTracking()
            .Where(survey => ids.Contains(survey.CandidateId))
            .ToListAsync(cancellationToken);
    }

    public Task AddAsync(DiversitySurvey survey, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(survey);
        _context.DiversitySurveys.Add(survey);
        return Task.CompletedTask;
    }
}
