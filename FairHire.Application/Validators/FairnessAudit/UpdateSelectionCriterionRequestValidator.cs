using FairHire.Application.DTOs.FairnessAudit;
using FairHire.Domain.Rules;
using FluentValidation;

namespace FairHire.Application.Validators.FairnessAudit;

public sealed class UpdateSelectionCriterionRequestValidator : AbstractValidator<UpdateSelectionCriterionRequest>
{
    public UpdateSelectionCriterionRequestValidator()
    {
        RuleFor(request => request.JobId).NotEmpty();
        RuleFor(request => request.CriterionId).NotEmpty();
        RuleFor(request => request.ActorId).NotEmpty();
        RuleFor(request => request.Name).NotEmpty().MaximumLength(200);
        RuleFor(request => request.Weight)
            .GreaterThan(SelectionCriteriaRules.MinimumWeightExclusive)
            .LessThanOrEqualTo(SelectionCriteriaRules.MaximumWeight);
        RuleFor(request => request.Description).MaximumLength(1000).When(request => request.Description is not null);
    }
}
