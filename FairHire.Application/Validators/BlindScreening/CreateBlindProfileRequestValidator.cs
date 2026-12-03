using FairHire.Application.DTOs.BlindScreening;
using FluentValidation;

namespace FairHire.Application.Validators.BlindScreening;

public sealed class CreateBlindProfileRequestValidator : AbstractValidator<CreateBlindProfileRequest>
{
    public CreateBlindProfileRequestValidator()
    {
        RuleFor(request => request.ApplicationId)
            .NotEmpty()
            .WithMessage("Application identifier is required.");

        RuleFor(request => request.ActorId)
            .NotEmpty()
            .WithMessage("Actor identifier is required.");
    }
}
