using FairHire.Application.Common;
using FairHire.Application.DTOs.Users;
using FluentValidation;

namespace FairHire.Application.Validators.Users;

public sealed class CreateUserRequestValidator : AbstractValidator<CreateUserRequest>
{
    public CreateUserRequestValidator()
    {
        RuleFor(request => request.ActorId).NotEmpty();

        RuleFor(request => request.Email)
            .NotEmpty()
            .MaximumLength(256)
            .EmailAddress();

        RuleFor(request => request.DisplayName)
            .NotEmpty()
            .MaximumLength(200);

        RuleFor(request => request.Password)
            .NotEmpty()
            .MinimumLength(12)
            .MaximumLength(256);

        RuleFor(request => request.Roles)
            .NotNull()
            .NotEmpty();

        RuleForEach(request => request.Roles)
            .Must(AppRoles.IsValid)
            .WithMessage("The role is not recognized.");

        RuleFor(request => request.Roles)
            .Must(roles => roles.Distinct(StringComparer.Ordinal).Count() == roles.Count)
            .When(request => request.Roles is not null)
            .WithMessage("Duplicate roles are not allowed.");
    }
}
