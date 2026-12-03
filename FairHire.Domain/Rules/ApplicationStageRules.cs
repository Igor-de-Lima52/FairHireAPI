using FairHire.Domain.Enums;
using FairHire.Domain.Exceptions;

namespace FairHire.Domain.Rules;

public static class ApplicationStageRules
{
    private static readonly IReadOnlyDictionary<ApplicationStage, ApplicationStage[]> AllowedTransitions =
        new Dictionary<ApplicationStage, ApplicationStage[]>
        {
            [ApplicationStage.Applied] = [ApplicationStage.Screening, ApplicationStage.Rejected],
            [ApplicationStage.Screening] = [ApplicationStage.Interview, ApplicationStage.Rejected],
            [ApplicationStage.Interview] = [ApplicationStage.Assessment, ApplicationStage.Rejected],
            [ApplicationStage.Assessment] = [ApplicationStage.FinalReview, ApplicationStage.Rejected],
            [ApplicationStage.FinalReview] = [ApplicationStage.Hired, ApplicationStage.Rejected]
        };

    public static void EnsureValidTransition(ApplicationStage currentStage, ApplicationStage newStage, string? rejectionReason)
    {
        if (!Enum.IsDefined(currentStage))
        {
            throw new DomainException("Current application stage is invalid.");
        }

        if (!Enum.IsDefined(newStage))
        {
            throw new DomainException("New application stage is invalid.");
        }

        if (currentStage == newStage)
        {
            throw new DomainException($"Application is already in the '{currentStage}' stage.");
        }

        if (currentStage is ApplicationStage.Hired or ApplicationStage.Rejected)
        {
            throw new DomainException($"Application in terminal stage '{currentStage}' cannot be advanced.");
        }

        if (!AllowedTransitions.TryGetValue(currentStage, out var allowedStages) || !allowedStages.Contains(newStage))
        {
            throw new DomainException($"Invalid stage transition from '{currentStage}' to '{newStage}'.");
        }

        if (newStage == ApplicationStage.Rejected && string.IsNullOrWhiteSpace(rejectionReason))
        {
            throw new DomainException("A rejection reason is required when rejecting an application.");
        }
    }

    public static ApplicationStatus GetStatusForStage(ApplicationStage stage)
    {
        return stage switch
        {
            ApplicationStage.Hired => ApplicationStatus.Hired,
            ApplicationStage.Rejected => ApplicationStatus.Rejected,
            _ => ApplicationStatus.Active
        };
    }
}
