using FairHire.Application.DTOs.Users;
using FluentValidation;

namespace FairHire.Application.Validators.Users;

public sealed class SetUserStatusRequestValidator : AbstractValidator<SetUserStatusRequest>
{
    public SetUserStatusRequestValidator()
    {
        RuleFor(request => request.ActorId).NotEmpty();
        RuleFor(request => request.UserId).NotEmpty();
    }
}
