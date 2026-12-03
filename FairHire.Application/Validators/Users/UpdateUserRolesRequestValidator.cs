using FairHire.Application.Common;
using FairHire.Application.DTOs.Users;
using FluentValidation;

namespace FairHire.Application.Validators.Users;

public sealed class UpdateUserRolesRequestValidator : AbstractValidator<UpdateUserRolesRequest>
{
    public UpdateUserRolesRequestValidator()
    {
        RuleFor(request => request.ActorId).NotEmpty();
        RuleFor(request => request.UserId).NotEmpty();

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
