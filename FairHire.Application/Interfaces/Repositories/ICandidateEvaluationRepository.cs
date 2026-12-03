using FairHire.Domain.Entities;

namespace FairHire.Application.Interfaces.Repositories;

public interface ICandidateEvaluationRepository
{
    Task<IReadOnlyList<CandidateEvaluation>> GetByApplicationIdAsync(
        Guid applicationId,
        CancellationToken cancellationToken = default);

    Task AddAsync(CandidateEvaluation evaluation, CancellationToken cancellationToken = default);
}
