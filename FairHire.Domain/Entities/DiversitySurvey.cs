using FairHire.Domain.Exceptions;

namespace FairHire.Domain.Entities;

public sealed class DiversitySurvey
{
    private DiversitySurvey()
    {
    }

    public DiversitySurvey(
        Guid candidateId,
        string? gender = null,
        string? raceOrEthnicity = null,
        string? disabilityStatus = null,
        bool consentRecorded = false,
        DateTime? consentTimestamp = null)
    {
        if (candidateId == Guid.Empty)
        {
            throw new DomainException("Diversity survey must reference a candidate.");
        }

        if (consentRecorded && !consentTimestamp.HasValue)
        {
            throw new DomainException("Consent timestamp is required when consent is recorded.");
        }

        if (!consentRecorded && consentTimestamp.HasValue)
        {
            throw new DomainException("Consent timestamp cannot be provided when consent is not recorded.");
        }

        Id = Guid.NewGuid();
        CandidateId = candidateId;
        Gender = Normalize(gender);
        RaceOrEthnicity = Normalize(raceOrEthnicity);
        DisabilityStatus = Normalize(disabilityStatus);
        ConsentRecorded = consentRecorded;
        ConsentTimestamp = consentTimestamp?.ToUniversalTime();
        CreatedAt = DateTime.UtcNow;
    }

    public Guid Id { get; private set; }

    public Guid CandidateId { get; private set; }

    public string? Gender { get; private set; }

    public string? RaceOrEthnicity { get; private set; }

    public string? DisabilityStatus { get; private set; }

    public bool ConsentRecorded { get; private set; }

    public DateTime? ConsentTimestamp { get; private set; }

    public DateTime CreatedAt { get; private set; }

    public DateTime? UpdatedAt { get; private set; }

    private static string? Normalize(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
