using FairHire.Application.Interfaces.Repositories;
using FairHire.Domain.Entities;
using FairHire.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace FairHire.Infrastructure.Repositories;

public sealed class CandidateEvaluationRepository : ICandidateEvaluationRepository
{
    private readonly FairHireDbContext _context;

    public CandidateEvaluationRepository(FairHireDbContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        _context = context;
    }

    public async Task<IReadOnlyList<CandidateEvaluation>> GetByApplicationIdAsync(
        Guid applicationId,
        CancellationToken cancellationToken = default)
    {
        return await _context.CandidateEvaluations
            .AsNoTracking()
            .Where(evaluation => evaluation.ApplicationId == applicationId)
            .OrderBy(evaluation => evaluation.CreatedAt)
            .ThenBy(evaluation => evaluation.Id)
            .ToListAsync(cancellationToken);
    }

    public Task AddAsync(CandidateEvaluation evaluation, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(evaluation);
        _context.CandidateEvaluations.Add(evaluation);
        return Task.CompletedTask;
    }
}
