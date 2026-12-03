using FairHire.Application.Common;
using FairHire.Application.DTOs.Users;
using FluentValidation;

namespace FairHire.Application.Validators.Users;

public sealed class UserQueryValidator : AbstractValidator<UserQuery>
{
    public UserQueryValidator()
    {
        RuleFor(query => query.Page).GreaterThanOrEqualTo(1);
        RuleFor(query => query.PageSize).InclusiveBetween(1, 100);
        RuleFor(query => query.Search).MaximumLength(200).When(query => query.Search is not null);

        RuleFor(query => query.Role)
            .Must(role => role is not null && AppRoles.IsValid(role))
            .When(query => !string.IsNullOrWhiteSpace(query.Role))
            .WithMessage("The role is not recognized.");
    }
}
