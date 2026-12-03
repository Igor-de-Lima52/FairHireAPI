using FairHire.Domain.Exceptions;

namespace FairHire.Domain.Entities;

public sealed class BlindProfileLanguage
{
    private BlindProfileLanguage()
    {
        Language = null!;
    }

    public BlindProfileLanguage(Guid blindProfileId, string language, string? proficiencyLevel = null)
    {
        if (blindProfileId == Guid.Empty)
        {
            throw new DomainException("Blind profile language must reference a blind profile.");
        }

        if (string.IsNullOrWhiteSpace(language))
        {
            throw new DomainException("Blind profile language is required.");
        }

        Id = Guid.NewGuid();
        BlindProfileId = blindProfileId;
        Language = language.Trim();
        ProficiencyLevel = string.IsNullOrWhiteSpace(proficiencyLevel) ? null : proficiencyLevel.Trim();
    }

    public Guid Id { get; private set; }

    public Guid BlindProfileId { get; private set; }

    public string Language { get; private set; }

    public string? ProficiencyLevel { get; private set; }
}
