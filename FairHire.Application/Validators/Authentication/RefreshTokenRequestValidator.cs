using FairHire.Application.DTOs.Authentication;
using FluentValidation;

namespace FairHire.Application.Validators.Authentication;

public sealed class RefreshTokenRequestValidator : AbstractValidator<RefreshTokenRequest>
{
    public RefreshTokenRequestValidator()
    {
        RuleFor(request => request.RefreshToken)
            .NotEmpty()
            .MaximumLength(512);
    }
}
