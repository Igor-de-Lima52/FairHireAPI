using FairHire.Application.Mapping;
using FairHire.Domain.Entities;
using FairHire.Domain.Enums;

namespace FairHire.Tests.Application.Mapping;

public sealed class PipelineEventMapperTests
{
    [Fact]
    public void ToDto_MapsPipelineEvent()
    {
        var pipelineEvent = PipelineEvent.Create(
            Guid.NewGuid(),
            ApplicationStage.Applied,
            ApplicationStage.Screening,
            Guid.NewGuid(),
            "Proceed.",
            "Screening approved.");

        var dto = PipelineEventMapper.ToDto(pipelineEvent);

        Assert.Equal(pipelineEvent.Id, dto.Id);
        Assert.Equal(pipelineEvent.ApplicationId, dto.ApplicationId);
        Assert.Equal(ApplicationStage.Applied, dto.PreviousStage);
        Assert.Equal(ApplicationStage.Screening, dto.NewStage);
        Assert.Equal("Proceed.", dto.Reason);
    }
}
