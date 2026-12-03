using FairHire.Application.DTOs.BlindScreening;
using FairHire.Domain.Entities;

namespace FairHire.Application.Mapping;

public static class CandidateEvaluationMapper
{
    public static CandidateEvaluationDto ToDto(CandidateEvaluation evaluation)
    {
        ArgumentNullException.ThrowIfNull(evaluation);

        return new CandidateEvaluationDto(
            evaluation.Id,
            evaluation.ApplicationId,
            evaluation.EvaluatorId,
            evaluation.TechnicalScore,
            evaluation.ExperienceScore,
            evaluation.ProblemSolvingScore,
            evaluation.CommunicationScore,
            evaluation.OverallScore,
            evaluation.Feedback,
            evaluation.CreatedAt);
    }
}
