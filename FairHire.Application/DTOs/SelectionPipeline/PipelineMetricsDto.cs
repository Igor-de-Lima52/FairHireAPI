namespace FairHire.Application.DTOs.SelectionPipeline;

public sealed record PipelineMetricsDto(
    int TotalApplications,
    int ActiveApplications,
    int HiredApplications,
    int RejectedApplications,
    IReadOnlyDictionary<string, int> ApplicationsByStage,
    IReadOnlyDictionary<string, double> StageConversionRates);
