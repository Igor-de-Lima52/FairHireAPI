namespace FairHire.Application.DTOs.BlindScreening;

public sealed record SubmitEvaluationRequest(
    Guid ApplicationId,
    Guid EvaluatorId,
    decimal TechnicalScore,
    decimal ExperienceScore,
    decimal ProblemSolvingScore,
    decimal CommunicationScore,
    string? Feedback = null);
