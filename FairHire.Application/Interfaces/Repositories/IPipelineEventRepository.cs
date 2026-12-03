using FairHire.Domain.Entities;

namespace FairHire.Application.Interfaces.Repositories;

public interface IPipelineEventRepository
{
    Task<IReadOnlyList<PipelineEvent>> GetByApplicationIdAsync(
        Guid applicationId,
        CancellationToken cancellationToken = default);

    Task AddAsync(PipelineEvent pipelineEvent, CancellationToken cancellationToken = default);
}
