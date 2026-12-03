namespace FairHire.Application.DTOs.BlindScreening;

public sealed record CandidateEvaluationDto(
    Guid Id,
    Guid ApplicationId,
    Guid EvaluatorId,
    decimal TechnicalScore,
    decimal ExperienceScore,
    decimal ProblemSolvingScore,
    decimal CommunicationScore,
    decimal OverallScore,
    string? Feedback,
    DateTime CreatedAt);
