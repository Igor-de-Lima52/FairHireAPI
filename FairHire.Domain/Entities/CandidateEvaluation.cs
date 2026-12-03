using FairHire.Domain.Exceptions;
using FairHire.Domain.Rules;

namespace FairHire.Domain.Entities;

public sealed class CandidateEvaluation
{
    private CandidateEvaluation()
    {
    }

    public CandidateEvaluation(
        Guid applicationId,
        Guid evaluatorId,
        decimal technicalScore,
        decimal experienceScore,
        decimal problemSolvingScore,
        decimal communicationScore,
        string? feedback = null)
    {
        if (applicationId == Guid.Empty)
        {
            throw new DomainException("Candidate evaluation must reference an application.");
        }

        if (evaluatorId == Guid.Empty)
        {
            throw new DomainException("Candidate evaluation must identify an evaluator.");
        }

        Id = Guid.NewGuid();
        ApplicationId = applicationId;
        EvaluatorId = evaluatorId;
        TechnicalScore = technicalScore;
        ExperienceScore = experienceScore;
        ProblemSolvingScore = problemSolvingScore;
        CommunicationScore = communicationScore;
        OverallScore = EvaluationScoreRules.CalculateOverallScore(
            technicalScore,
            experienceScore,
            problemSolvingScore,
            communicationScore);
        Feedback = string.IsNullOrWhiteSpace(feedback) ? null : feedback.Trim();
        CreatedAt = DateTime.UtcNow;
    }

    public Guid Id { get; private set; }

    public Guid ApplicationId { get; private set; }

    public Guid EvaluatorId { get; private set; }

    public decimal TechnicalScore { get; private set; }

    public decimal ExperienceScore { get; private set; }

    public decimal ProblemSolvingScore { get; private set; }

    public decimal CommunicationScore { get; private set; }

    public decimal OverallScore { get; private set; }

    public string? Feedback { get; private set; }

    public DateTime CreatedAt { get; private set; }
}
