using FairHire.Application.DTOs.Authentication;
using FluentValidation;

namespace FairHire.Application.Validators.Authentication;

public sealed class LogoutRequestValidator : AbstractValidator<LogoutRequest>
{
    public LogoutRequestValidator()
    {
        RuleFor(request => request.RefreshToken)
            .NotEmpty()
            .MaximumLength(512);
    }
}
