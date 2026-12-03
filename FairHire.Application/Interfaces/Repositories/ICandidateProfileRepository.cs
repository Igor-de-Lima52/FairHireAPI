using FairHire.Domain.Entities;

namespace FairHire.Application.Interfaces.Repositories;

public interface ICandidateProfileRepository
{
    Task<CandidateProfile?> GetByCandidateIdAsync(
        Guid candidateId,
        CancellationToken cancellationToken = default);

    Task<CandidateProfile?> GetByCandidateIdWithDetailsAsync(
        Guid candidateId,
        CancellationToken cancellationToken = default);

    Task AddAsync(CandidateProfile profile, CancellationToken cancellationToken = default);
}
