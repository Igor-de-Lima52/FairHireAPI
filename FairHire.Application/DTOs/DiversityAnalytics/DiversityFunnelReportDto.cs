namespace FairHire.Application.DTOs.DiversityAnalytics;

public sealed record DiversityFunnelReportDto(
    Guid? JobId,
    int TotalApplications,
    IReadOnlyDictionary<string, int> CandidatesByStage,
    IReadOnlyDictionary<string, double> StageConversionRates,
    IReadOnlyDictionary<string, double> DiversityMetrics,
    bool SmallGroupsSuppressed,
    int MinimumGroupSize,
    string Disclaimer);
