using FairHire.Domain.Exceptions;

namespace FairHire.Domain.Rules;

public static class EvaluationScoreRules
{
    public const decimal MinimumScore = 0m;
    public const decimal MaximumScore = 10m;

    public static void EnsureValidScore(decimal score, string scoreName)
    {
        if (score < MinimumScore || score > MaximumScore)
        {
            throw new DomainException(
                $"{scoreName} must be between {MinimumScore} and {MaximumScore}.");
        }
    }

    public static decimal CalculateOverallScore(
        decimal technicalScore,
        decimal experienceScore,
        decimal problemSolvingScore,
        decimal communicationScore)
    {
        EnsureValidScore(technicalScore, nameof(technicalScore));
        EnsureValidScore(experienceScore, nameof(experienceScore));
        EnsureValidScore(problemSolvingScore, nameof(problemSolvingScore));
        EnsureValidScore(communicationScore, nameof(communicationScore));

        var average = (technicalScore + experienceScore + problemSolvingScore + communicationScore) / 4m;

        return Math.Round(average, 2, MidpointRounding.AwayFromZero);
    }
}
