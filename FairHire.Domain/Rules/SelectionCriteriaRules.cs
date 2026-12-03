using FairHire.Domain.Entities;
using FairHire.Domain.Exceptions;

namespace FairHire.Domain.Rules;

public static class SelectionCriteriaRules
{
    public const decimal MinimumWeightExclusive = 0m;
    public const decimal MaximumWeight = 100m;
    public const decimal RequiredActiveWeightTotal = 100m;

    public static void EnsureValidWeight(decimal weight)
    {
        if (weight <= MinimumWeightExclusive || weight > MaximumWeight)
        {
            throw new DomainException(
                $"Criterion weight must be greater than {MinimumWeightExclusive} and at most {MaximumWeight}.");
        }
    }

    public static void EnsureActiveWeightsTotalOneHundred(IEnumerable<JobSelectionCriterion> criteria)
    {
        ArgumentNullException.ThrowIfNull(criteria);

        var total = criteria.Where(criterion => criterion.IsActive).Sum(criterion => criterion.Weight);

        if (total != RequiredActiveWeightTotal)
        {
            throw new DomainException(
                $"Active selection criteria weights must total {RequiredActiveWeightTotal}, but the current total is {total}.");
        }
    }
}
