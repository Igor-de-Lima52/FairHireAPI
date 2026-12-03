using FairHire.Domain.Exceptions;

namespace FairHire.Domain.Entities;

public sealed class BlindProfileSkill
{
    private BlindProfileSkill()
    {
        Name = null!;
    }

    public BlindProfileSkill(Guid blindProfileId, string name, string? proficiencyLevel = null)
    {
        if (blindProfileId == Guid.Empty)
        {
            throw new DomainException("Blind profile skill must reference a blind profile.");
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("Blind profile skill name is required.");
        }

        Id = Guid.NewGuid();
        BlindProfileId = blindProfileId;
        Name = name.Trim();
        ProficiencyLevel = string.IsNullOrWhiteSpace(proficiencyLevel) ? null : proficiencyLevel.Trim();
    }

    public Guid Id { get; private set; }

    public Guid BlindProfileId { get; private set; }

    public string Name { get; private set; }

    public string? ProficiencyLevel { get; private set; }
}
