using FairHire.Application.DTOs.SelectionPipeline;
using FairHire.Domain.Enums;
using FluentValidation;

namespace FairHire.Application.Validators.SelectionPipeline;

public sealed class AdvanceApplicationStageRequestValidator : AbstractValidator<AdvanceApplicationStageRequest>
{
    public AdvanceApplicationStageRequestValidator()
    {
        RuleFor(request => request.ApplicationId)
            .NotEmpty()
            .WithMessage("Application identifier is required.");

        RuleFor(request => request.NewStage)
            .IsInEnum()
            .WithMessage("New application stage is invalid.");

        RuleFor(request => request.ChangedBy)
            .NotEmpty()
            .WithMessage("Actor identifier is required.");

        RuleFor(request => request.Reason)
            .NotEmpty()
            .When(request => request.NewStage == ApplicationStage.Rejected)
            .WithMessage("A rejection reason is required when rejecting an application.");

        RuleFor(request => request.Reason)
            .MaximumLength(500)
            .When(request => request.Reason is not null);

        RuleFor(request => request.Notes)
            .MaximumLength(2000)
            .When(request => request.Notes is not null);
    }
}
