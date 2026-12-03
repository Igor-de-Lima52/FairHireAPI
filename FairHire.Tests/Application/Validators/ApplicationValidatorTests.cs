using FairHire.Application.DTOs.BlindScreening;
using FairHire.Application.DTOs.DiversityAnalytics;
using FairHire.Application.DTOs.FairnessAudit;
using FairHire.Application.DTOs.SelectionPipeline;
using FairHire.Application.Validators.BlindScreening;
using FairHire.Application.Validators.DiversityAnalytics;
using FairHire.Application.Validators.FairnessAudit;
using FairHire.Application.Validators.SelectionPipeline;
using FairHire.Domain.Enums;

namespace FairHire.Tests.Application.Validators;

public sealed class ApplicationValidatorTests
{
    [Fact]
    public void CreateBlindProfileRequestValidator_WithValidIds_IsValid()
    {
        var validator = new CreateBlindProfileRequestValidator();

        var result = validator.Validate(new CreateBlindProfileRequest(Guid.NewGuid(), Guid.NewGuid()));

        Assert.True(result.IsValid);
    }

    [Fact]
    public void CreateBlindProfileRequestValidator_WithEmptyIds_IsInvalid()
    {
        var validator = new CreateBlindProfileRequestValidator();

        var result = validator.Validate(new CreateBlindProfileRequest(Guid.Empty, Guid.Empty));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, failure => failure.PropertyName == nameof(CreateBlindProfileRequest.ApplicationId));
        Assert.Contains(result.Errors, failure => failure.PropertyName == nameof(CreateBlindProfileRequest.ActorId));
    }

    [Fact]
    public void AdvanceApplicationStageRequestValidator_WithValidRequest_IsValid()
    {
        var validator = new AdvanceApplicationStageRequestValidator();

        var result = validator.Validate(new AdvanceApplicationStageRequest(
            Guid.NewGuid(),
            ApplicationStage.Screening,
            Guid.NewGuid(),
            Notes: "Proceed."));

        Assert.True(result.IsValid);
    }

    [Fact]
    public void AdvanceApplicationStageRequestValidator_WithEmptyIds_IsInvalid()
    {
        var validator = new AdvanceApplicationStageRequestValidator();

        var result = validator.Validate(new AdvanceApplicationStageRequest(
            Guid.Empty,
            ApplicationStage.Screening,
            Guid.Empty));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, failure => failure.PropertyName == nameof(AdvanceApplicationStageRequest.ApplicationId));
        Assert.Contains(result.Errors, failure => failure.PropertyName == nameof(AdvanceApplicationStageRequest.ChangedBy));
    }

    [Fact]
    public void AdvanceApplicationStageRequestValidator_WithInvalidStage_IsInvalid()
    {
        var validator = new AdvanceApplicationStageRequestValidator();

        var result = validator.Validate(new AdvanceApplicationStageRequest(
            Guid.NewGuid(),
            (ApplicationStage)999,
            Guid.NewGuid()));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, failure => failure.PropertyName == nameof(AdvanceApplicationStageRequest.NewStage));
    }

    [Fact]
    public void AdvanceApplicationStageRequestValidator_WhenRejectedWithoutReason_IsInvalid()
    {
        var validator = new AdvanceApplicationStageRequestValidator();

        var result = validator.Validate(new AdvanceApplicationStageRequest(
            Guid.NewGuid(),
            ApplicationStage.Rejected,
            Guid.NewGuid()));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, failure => failure.PropertyName == nameof(AdvanceApplicationStageRequest.Reason));
    }

    [Fact]
    public void AdvanceApplicationStageRequestValidator_WithLongReason_IsInvalid()
    {
        var validator = new AdvanceApplicationStageRequestValidator();

        var result = validator.Validate(new AdvanceApplicationStageRequest(
            Guid.NewGuid(),
            ApplicationStage.Rejected,
            Guid.NewGuid(),
            Reason: new string('a', 501)));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, failure => failure.PropertyName == nameof(AdvanceApplicationStageRequest.Reason));
    }

    [Fact]
    public void AdvanceApplicationStageRequestValidator_WithLongNotes_IsInvalid()
    {
        var validator = new AdvanceApplicationStageRequestValidator();

        var result = validator.Validate(new AdvanceApplicationStageRequest(
            Guid.NewGuid(),
            ApplicationStage.Screening,
            Guid.NewGuid(),
            Notes: new string('a', 2001)));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, failure => failure.PropertyName == nameof(AdvanceApplicationStageRequest.Notes));
    }

    [Fact]
    public void JobRequestValidators_WithEmptyJobId_AreInvalid()
    {
        var diversityResult = new DiversityMetricsRequestValidator()
            .Validate(new DiversityMetricsRequest(Guid.Empty));
        var fairnessResult = new FairnessAuditRequestValidator()
            .Validate(new FairnessAuditRequest(Guid.Empty));

        Assert.False(diversityResult.IsValid);
        Assert.False(fairnessResult.IsValid);
    }
}
