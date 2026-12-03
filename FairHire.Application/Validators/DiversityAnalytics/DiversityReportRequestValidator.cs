using FairHire.Application.DTOs.DiversityAnalytics;
using FluentValidation;

namespace FairHire.Application.Validators.DiversityAnalytics;

public sealed class DiversityReportRequestValidator : AbstractValidator<DiversityReportRequest>
{
    public DiversityReportRequestValidator()
    {
        RuleFor(request => request.JobId).NotEmpty();
    }
}
