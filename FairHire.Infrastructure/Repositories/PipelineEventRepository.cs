using FairHire.Application.Interfaces.Repositories;
using FairHire.Domain.Entities;
using FairHire.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace FairHire.Infrastructure.Repositories;

public sealed class PipelineEventRepository : IPipelineEventRepository
{
    private readonly FairHireDbContext _context;

    public PipelineEventRepository(FairHireDbContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        _context = context;
    }

    public async Task<IReadOnlyList<PipelineEvent>> GetByApplicationIdAsync(
        Guid applicationId,
        CancellationToken cancellationToken = default)
    {
        return await _context.PipelineEvents
            .AsNoTracking()
            .Where(pipelineEvent => pipelineEvent.ApplicationId == applicationId)
            .OrderBy(pipelineEvent => pipelineEvent.CreatedAt)
            .ThenBy(pipelineEvent => pipelineEvent.Id)
            .ToListAsync(cancellationToken);
    }

    public Task AddAsync(PipelineEvent pipelineEvent, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(pipelineEvent);
        _context.PipelineEvents.Add(pipelineEvent);
        return Task.CompletedTask;
    }
}
