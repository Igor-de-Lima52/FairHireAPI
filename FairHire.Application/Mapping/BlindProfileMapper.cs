using FairHire.Application.DTOs.BlindScreening;
using FairHire.Domain.Entities;

namespace FairHire.Application.Mapping;

public static class BlindProfileMapper
{
    public static BlindProfileDto ToDto(BlindProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);

        return new BlindProfileDto(
            profile.Id,
            profile.ApplicationId,
            profile.AnonymousCandidateCode,
            profile.Education,
            profile.YearsOfExperience,
            profile.ProfessionalSummary,
            profile.EvaluationStatus,
            profile.CreatedAt,
            profile.Skills
                .Select(skill => new BlindProfileSkillDto(skill.Name, skill.ProficiencyLevel))
                .ToArray(),
            profile.Certifications
                .Select(certification => new BlindProfileCertificationDto(certification.Name, certification.Issuer))
                .ToArray(),
            profile.Languages
                .Select(language => new BlindProfileLanguageDto(language.Language, language.ProficiencyLevel))
                .ToArray());
    }
}
