using FairHire.Domain.Exceptions;

namespace FairHire.Domain.Entities;

public sealed class CandidateLanguage
{
    private CandidateLanguage()
    {
        Language = null!;
    }

    public CandidateLanguage(Guid candidateProfileId, string language, string? proficiencyLevel = null)
    {
        if (candidateProfileId == Guid.Empty)
        {
            throw new DomainException("Candidate language must reference a candidate profile.");
        }

        if (string.IsNullOrWhiteSpace(language))
        {
            throw new DomainException("Candidate language is required.");
        }

        Id = Guid.NewGuid();
        CandidateProfileId = candidateProfileId;
        Language = language.Trim();
        ProficiencyLevel = string.IsNullOrWhiteSpace(proficiencyLevel) ? null : proficiencyLevel.Trim();
    }

    public Guid Id { get; private set; }

    public Guid CandidateProfileId { get; private set; }

    public string Language { get; private set; }

    public string? ProficiencyLevel { get; private set; }
}
