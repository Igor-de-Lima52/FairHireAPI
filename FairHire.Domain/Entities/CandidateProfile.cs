using FairHire.Domain.Exceptions;

namespace FairHire.Domain.Entities;

public sealed class CandidateProfile
{
    private readonly List<CandidateSkill> _skills = new();
    private readonly List<CandidateCertification> _certifications = new();
    private readonly List<CandidateLanguage> _languages = new();

    private CandidateProfile()
    {
    }

    public CandidateProfile(
        Guid candidateId,
        string? education,
        int yearsOfExperience,
        string? professionalSummary)
    {
        if (candidateId == Guid.Empty)
        {
            throw new DomainException("Candidate profile must reference a candidate.");
        }

        if (yearsOfExperience < 0)
        {
            throw new DomainException("Years of experience cannot be negative.");
        }

        Id = Guid.NewGuid();
        CandidateId = candidateId;
        Education = Normalize(education);
        YearsOfExperience = yearsOfExperience;
        ProfessionalSummary = Normalize(professionalSummary);
        CreatedAt = DateTime.UtcNow;
    }

    public Guid Id { get; private set; }

    public Guid CandidateId { get; private set; }

    public string? Education { get; private set; }

    public int YearsOfExperience { get; private set; }

    public string? ProfessionalSummary { get; private set; }

    public DateTime CreatedAt { get; private set; }

    public DateTime? UpdatedAt { get; private set; }

    public IReadOnlyCollection<CandidateSkill> Skills => _skills.AsReadOnly();

    public IReadOnlyCollection<CandidateCertification> Certifications => _certifications.AsReadOnly();

    public IReadOnlyCollection<CandidateLanguage> Languages => _languages.AsReadOnly();

    public void AddSkill(CandidateSkill skill)
    {
        ArgumentNullException.ThrowIfNull(skill);
        _skills.Add(skill);
        UpdatedAt = DateTime.UtcNow;
    }

    public void AddCertification(CandidateCertification certification)
    {
        ArgumentNullException.ThrowIfNull(certification);
        _certifications.Add(certification);
        UpdatedAt = DateTime.UtcNow;
    }

    public void AddLanguage(CandidateLanguage language)
    {
        ArgumentNullException.ThrowIfNull(language);
        _languages.Add(language);
        UpdatedAt = DateTime.UtcNow;
    }

    private static string? Normalize(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
