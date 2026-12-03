using FairHire.Application.DTOs.DiversityAnalytics;
using FluentValidation;

namespace FairHire.Application.Validators.DiversityAnalytics;

public sealed class DiversityMetricsRequestValidator : AbstractValidator<DiversityMetricsRequest>
{
    public DiversityMetricsRequestValidator()
    {
        RuleFor(request => request.JobId)
            .NotEmpty()
            .WithMessage("Job identifier is required.");
    }
}
