using FairHire.Domain.Entities;

namespace FairHire.Application.Interfaces.Repositories;

public interface IDiversitySurveyRepository
{
    Task<DiversitySurvey?> GetByCandidateIdAsync(
        Guid candidateId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DiversitySurvey>> GetByCandidateIdsAsync(
        IReadOnlyCollection<Guid> candidateIds,
        CancellationToken cancellationToken = default);

    Task AddAsync(DiversitySurvey survey, CancellationToken cancellationToken = default);
}
