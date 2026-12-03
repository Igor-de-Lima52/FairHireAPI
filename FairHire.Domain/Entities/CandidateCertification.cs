using FairHire.Domain.Exceptions;

namespace FairHire.Domain.Entities;

public sealed class CandidateCertification
{
    private CandidateCertification()
    {
        Name = null!;
    }

    public CandidateCertification(
        Guid candidateProfileId,
        string name,
        string? issuer = null,
        DateTime? issuedAt = null,
        DateTime? expiresAt = null)
    {
        if (candidateProfileId == Guid.Empty)
        {
            throw new DomainException("Candidate certification must reference a candidate profile.");
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("Candidate certification name is required.");
        }

        if (issuedAt.HasValue && expiresAt.HasValue && expiresAt.Value < issuedAt.Value)
        {
            throw new DomainException("Certification expiration date cannot be before the issue date.");
        }

        Id = Guid.NewGuid();
        CandidateProfileId = candidateProfileId;
        Name = name.Trim();
        Issuer = string.IsNullOrWhiteSpace(issuer) ? null : issuer.Trim();
        IssuedAt = issuedAt?.ToUniversalTime();
        ExpiresAt = expiresAt?.ToUniversalTime();
    }

    public Guid Id { get; private set; }

    public Guid CandidateProfileId { get; private set; }

    public string Name { get; private set; }

    public string? Issuer { get; private set; }

    public DateTime? IssuedAt { get; private set; }

    public DateTime? ExpiresAt { get; private set; }
}
