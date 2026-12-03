using FairHire.Application.DTOs.Users;
using FluentValidation;

namespace FairHire.Application.Validators.Users;

public sealed class ResetUserPasswordRequestValidator : AbstractValidator<ResetUserPasswordRequest>
{
    public ResetUserPasswordRequestValidator()
    {
        RuleFor(request => request.ActorId).NotEmpty();
        RuleFor(request => request.UserId).NotEmpty();
        RuleFor(request => request.NewPassword)
            .NotEmpty()
            .MinimumLength(12)
            .MaximumLength(256);
    }
}
