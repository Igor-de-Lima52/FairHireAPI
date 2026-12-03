using FairHire.Application.DTOs.FairnessAudit;
using FluentValidation;

namespace FairHire.Application.Validators.FairnessAudit;

public sealed class AuditLogQueryValidator : AbstractValidator<AuditLogQuery>
{
    public AuditLogQueryValidator()
    {
        RuleFor(query => query.From)
            .LessThanOrEqualTo(query => query.To)
            .When(query => query.From.HasValue && query.To.HasValue)
            .WithMessage("The from date must be earlier than or equal to the to date.");
    }
}
