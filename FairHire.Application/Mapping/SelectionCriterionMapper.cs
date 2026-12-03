using FairHire.Application.DTOs.FairnessAudit;
using FairHire.Domain.Entities;

namespace FairHire.Application.Mapping;

public static class SelectionCriterionMapper
{
    public static SelectionCriterionDto ToDto(JobSelectionCriterion criterion)
    {
        ArgumentNullException.ThrowIfNull(criterion);

        return new SelectionCriterionDto(
            criterion.Id,
            criterion.JobId,
            criterion.Name,
            criterion.Description,
            criterion.Weight,
            criterion.IsActive,
            criterion.CreatedAt,
            criterion.UpdatedAt);
    }
}
