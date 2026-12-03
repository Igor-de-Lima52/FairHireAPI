using FairHire.Application.DTOs.SelectionPipeline;
using ApplicationEntity = FairHire.Domain.Entities.Application;

namespace FairHire.Application.Mapping;

public static class ApplicationSummaryMapper
{
    public static ApplicationSummaryDto ToDto(ApplicationEntity application)
    {
        ArgumentNullException.ThrowIfNull(application);

        return new ApplicationSummaryDto(
            application.Id,
            application.JobId,
            application.CurrentStage,
            application.Status,
            application.AppliedAt,
            application.UpdatedAt);
    }
}
