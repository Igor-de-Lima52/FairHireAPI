using FairHire.Domain.Enums;
using FairHire.Domain.Exceptions;

namespace FairHire.Domain.Entities;

public sealed class BlindProfile
{
    private readonly List<BlindProfileSkill> _skills = new();
    private readonly List<BlindProfileCertification> _certifications = new();
    private readonly List<BlindProfileLanguage> _languages = new();

    private BlindProfile()
    {
        AnonymousCandidateCode = null!;
    }

    public BlindProfile(
        Guid applicationId,
        string anonymousCandidateCode,
        string? education,
        int yearsOfExperience,
        string? professionalSummary)
    {
        if (applicationId == Guid.Empty)
        {
            throw new DomainException("Blind profile must reference an application.");
        }

        if (string.IsNullOrWhiteSpace(anonymousCandidateCode))
        {
            throw new DomainException("Anonymous candidate code is required.");
        }

        if (yearsOfExperience < 0)
        {
            throw new DomainException("Years of experience cannot be negative.");
        }

        Id = Guid.NewGuid();
        ApplicationId = applicationId;
        AnonymousCandidateCode = anonymousCandidateCode.Trim();
        Education = Normalize(education);
        YearsOfExperience = yearsOfExperience;
        ProfessionalSummary = Normalize(professionalSummary);
        EvaluationStatus = EvaluationStatus.Pending;
        CreatedAt = DateTime.UtcNow;
    }

    public Guid Id { get; private set; }

    public Guid ApplicationId { get; private set; }

    public string AnonymousCandidateCode { get; private set; }

    public string? Education { get; private set; }

    public int YearsOfExperience { get; private set; }

    public string? ProfessionalSummary { get; private set; }

    public EvaluationStatus EvaluationStatus { get; private set; }

    public DateTime CreatedAt { get; private set; }

    public DateTime? UpdatedAt { get; private set; }

    public IReadOnlyCollection<BlindProfileSkill> Skills => _skills.AsReadOnly();

    public IReadOnlyCollection<BlindProfileCertification> Certifications => _certifications.AsReadOnly();

    public IReadOnlyCollection<BlindProfileLanguage> Languages => _languages.AsReadOnly();

    public void AddSkill(BlindProfileSkill skill)
    {
        ArgumentNullException.ThrowIfNull(skill);

        if (skill.BlindProfileId != Id)
        {
            throw new DomainException("Blind profile skill must belong to this blind profile.");
        }

        _skills.Add(skill);
        UpdatedAt = DateTime.UtcNow;
    }

    public void AddCertification(BlindProfileCertification certification)
    {
        ArgumentNullException.ThrowIfNull(certification);

        if (certification.BlindProfileId != Id)
        {
            throw new DomainException("Blind profile certification must belong to this blind profile.");
        }

        _certifications.Add(certification);
        UpdatedAt = DateTime.UtcNow;
    }

    public void AddLanguage(BlindProfileLanguage language)
    {
        ArgumentNullException.ThrowIfNull(language);

        if (language.BlindProfileId != Id)
        {
            throw new DomainException("Blind profile language must belong to this blind profile.");
        }

        _languages.Add(language);
        UpdatedAt = DateTime.UtcNow;
    }

    public void ChangeEvaluationStatus(EvaluationStatus evaluationStatus)
    {
        if (!Enum.IsDefined(evaluationStatus))
        {
            throw new DomainException("Blind profile evaluation status is invalid.");
        }

        EvaluationStatus = evaluationStatus;
        UpdatedAt = DateTime.UtcNow;
    }

    private static string? Normalize(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
