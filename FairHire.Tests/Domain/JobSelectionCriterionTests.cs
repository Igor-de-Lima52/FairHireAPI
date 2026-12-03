using FairHire.Domain.Entities;
using FairHire.Domain.Exceptions;

namespace FairHire.Tests.Domain;

public sealed class JobSelectionCriterionTests
{
    [Fact]
    public void Constructor_WithZeroWeight_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() =>
            new JobSelectionCriterion(Guid.NewGuid(), "Communication", 0m));
    }

    [Fact]
    public void Constructor_WithWeightAboveOneHundred_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() =>
            new JobSelectionCriterion(Guid.NewGuid(), "Communication", 100.01m));
    }

    [Fact]
    public void Constructor_WithMaximumWeight_IsAccepted()
    {
        var criterion = new JobSelectionCriterion(Guid.NewGuid(), "Communication", 100m);

        Assert.Equal(100m, criterion.Weight);
        Assert.True(criterion.IsActive);
    }

    [Theory]
    [InlineData(60, 30)]
    [InlineData(50, 40)]
    [InlineData(100, 1)]
    public void EnsureActiveWeightsTotalOneHundred_WhenActiveWeightsDoNotTotalOneHundred_Throws(
        int firstWeight,
        int secondWeight)
    {
        var jobId = Guid.NewGuid();
        var criteria = new[]
        {
            new JobSelectionCriterion(jobId, "First", firstWeight),
            new JobSelectionCriterion(jobId, "Second", secondWeight)
        };

        Assert.Throws<DomainException>(() => JobSelectionCriterion.EnsureActiveWeightsTotalOneHundred(criteria));
    }

    [Fact]
    public void EnsureActiveWeightsTotalOneHundred_WhenActiveWeightsTotalOneHundred_DoesNotThrow()
    {
        var jobId = Guid.NewGuid();
        var criteria = new[]
        {
            new JobSelectionCriterion(jobId, "Technical", 60m),
            new JobSelectionCriterion(jobId, "Experience", 40m),
            new JobSelectionCriterion(jobId, "Optional", 50m, isActive: false)
        };

        JobSelectionCriterion.EnsureActiveWeightsTotalOneHundred(criteria);
    }
}
