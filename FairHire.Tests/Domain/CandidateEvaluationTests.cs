using FairHire.Domain.Entities;
using FairHire.Domain.Exceptions;

namespace FairHire.Tests.Domain;

public sealed class CandidateEvaluationTests
{
    [Fact]
    public void Constructor_CalculatesOverallScoreFromAllCriteria()
    {
        var evaluation = new CandidateEvaluation(
            Guid.NewGuid(),
            Guid.NewGuid(),
            technicalScore: 8m,
            experienceScore: 6m,
            problemSolvingScore: 4m,
            communicationScore: 2m);

        Assert.Equal(5m, evaluation.OverallScore);
        Assert.Equal(DateTimeKind.Utc, evaluation.CreatedAt.Kind);
    }

    [Theory]
    [InlineData(-0.01)]
    [InlineData(10.01)]
    public void Constructor_WithScoreOutsideValidRange_ThrowsDomainException(double invalidScore)
    {
        var score = (decimal)invalidScore;

        Assert.Throws<DomainException>(() =>
            new CandidateEvaluation(Guid.NewGuid(), Guid.NewGuid(), score, 5m, 5m, 5m));
    }

    [Fact]
    public void Constructor_WithEmptyEvaluatorId_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() =>
            new CandidateEvaluation(Guid.NewGuid(), Guid.Empty, 5m, 5m, 5m, 5m));
    }
}
