using FairHire.Domain.Exceptions;

namespace FairHire.Domain.Entities;

public sealed class BlindProfileCertification
{
    private BlindProfileCertification()
    {
        Name = null!;
    }

    public BlindProfileCertification(Guid blindProfileId, string name, string? issuer = null)
    {
        if (blindProfileId == Guid.Empty)
        {
            throw new DomainException("Blind profile certification must reference a blind profile.");
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("Blind profile certification name is required.");
        }

        Id = Guid.NewGuid();
        BlindProfileId = blindProfileId;
        Name = name.Trim();
        Issuer = string.IsNullOrWhiteSpace(issuer) ? null : issuer.Trim();
    }

    public Guid Id { get; private set; }

    public Guid BlindProfileId { get; private set; }

    public string Name { get; private set; }

    public string? Issuer { get; private set; }
}
