using FairHire.Application.DTOs.BlindScreening;
using FairHire.Domain.Rules;
using FluentValidation;

namespace FairHire.Application.Validators.BlindScreening;

public sealed class SubmitEvaluationRequestValidator : AbstractValidator<SubmitEvaluationRequest>
{
    public SubmitEvaluationRequestValidator()
    {
        RuleFor(request => request.ApplicationId)
            .NotEmpty()
            .WithMessage("Application identifier is required.");

        RuleFor(request => request.EvaluatorId)
            .NotEmpty()
            .WithMessage("Evaluator identifier is required.");

        RuleFor(request => request.TechnicalScore)
            .InclusiveBetween(EvaluationScoreRules.MinimumScore, EvaluationScoreRules.MaximumScore);

        RuleFor(request => request.ExperienceScore)
            .InclusiveBetween(EvaluationScoreRules.MinimumScore, EvaluationScoreRules.MaximumScore);

        RuleFor(request => request.ProblemSolvingScore)
            .InclusiveBetween(EvaluationScoreRules.MinimumScore, EvaluationScoreRules.MaximumScore);

        RuleFor(request => request.CommunicationScore)
            .InclusiveBetween(EvaluationScoreRules.MinimumScore, EvaluationScoreRules.MaximumScore);

        RuleFor(request => request.Feedback)
            .MaximumLength(2000)
            .When(request => request.Feedback is not null);
    }
}
