namespace FairHire.API.Models.Requests;

public sealed record SubmitEvaluationApiRequest(
    decimal TechnicalScore,
    decimal ExperienceScore,
    decimal ProblemSolvingScore,
    decimal CommunicationScore,
    string? Feedback = null);
