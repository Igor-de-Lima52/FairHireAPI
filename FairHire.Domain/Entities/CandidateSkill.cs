using FairHire.Domain.Exceptions;

namespace FairHire.Domain.Entities;

public sealed class CandidateSkill
{
    private CandidateSkill()
    {
        Name = null!;
    }

    public CandidateSkill(Guid candidateProfileId, string name, string? proficiencyLevel = null)
    {
        if (candidateProfileId == Guid.Empty)
        {
            throw new DomainException("Candidate skill must reference a candidate profile.");
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("Candidate skill name is required.");
        }

        Id = Guid.NewGuid();
        CandidateProfileId = candidateProfileId;
        Name = name.Trim();
        ProficiencyLevel = string.IsNullOrWhiteSpace(proficiencyLevel) ? null : proficiencyLevel.Trim();
    }

    public Guid Id { get; private set; }

    public Guid CandidateProfileId { get; private set; }

    public string Name { get; private set; }

    public string? ProficiencyLevel { get; private set; }
}
