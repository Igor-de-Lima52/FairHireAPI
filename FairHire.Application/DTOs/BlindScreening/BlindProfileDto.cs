using FairHire.Domain.Enums;

namespace FairHire.Application.DTOs.BlindScreening;

public sealed record BlindProfileDto(
    Guid Id,
    Guid ApplicationId,
    string AnonymousCandidateCode,
    string? Education,
    int YearsOfExperience,
    string? ProfessionalSummary,
    EvaluationStatus EvaluationStatus,
    DateTime CreatedAt,
    IReadOnlyCollection<BlindProfileSkillDto> Skills,
    IReadOnlyCollection<BlindProfileCertificationDto> Certifications,
    IReadOnlyCollection<BlindProfileLanguageDto> Languages);
