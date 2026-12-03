using FairHire.Application.DTOs.Authentication;
using FluentValidation;

namespace FairHire.Application.Validators.Authentication;

public sealed class ChangePasswordRequestValidator : AbstractValidator<ChangePasswordRequest>
{
    public ChangePasswordRequestValidator()
    {
        RuleFor(request => request.UserId).NotEmpty();

        RuleFor(request => request.CurrentPassword)
            .NotEmpty()
            .MaximumLength(256);

        RuleFor(request => request.NewPassword)
            .NotEmpty()
            .MinimumLength(12)
            .MaximumLength(256)
            .NotEqual(request => request.CurrentPassword)
            .WithMessage("The new password must be different from the current password.");
    }
}
