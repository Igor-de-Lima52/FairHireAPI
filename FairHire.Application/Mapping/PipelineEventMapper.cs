using FairHire.Application.DTOs.SelectionPipeline;
using FairHire.Domain.Entities;

namespace FairHire.Application.Mapping;

public static class PipelineEventMapper
{
    public static PipelineEventDto ToDto(PipelineEvent pipelineEvent)
    {
        ArgumentNullException.ThrowIfNull(pipelineEvent);

        return new PipelineEventDto(
            pipelineEvent.Id,
            pipelineEvent.ApplicationId,
            pipelineEvent.PreviousStage,
            pipelineEvent.NewStage,
            pipelineEvent.ChangedBy,
            pipelineEvent.Reason,
            pipelineEvent.Notes,
            pipelineEvent.CreatedAt);
    }
}
