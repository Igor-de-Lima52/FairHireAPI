using FairHire.Application.DTOs.FairnessAudit;
using FluentValidation;

namespace FairHire.Application.Validators.FairnessAudit;

public sealed class FairnessAuditRequestValidator : AbstractValidator<FairnessAuditRequest>
{
    public FairnessAuditRequestValidator()
    {
        RuleFor(request => request.JobId)
            .NotEmpty()
            .WithMessage("Job identifier is required.");
    }
}
