namespace FairHire.Application.DTOs.DiversityAnalytics;

public sealed record DiversityComparisonDto(
    Guid JobId,
    IReadOnlyDictionary<string, double> Metrics,
    bool SmallGroupsSuppressed,
    int MinimumGroupSize,
    string Disclaimer);
