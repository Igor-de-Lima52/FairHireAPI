namespace FairHire.Application.DTOs.DiversityAnalytics;

public sealed record DiversityMetricEntryDto(
    string Stage,
    string Dimension,
    string Group,
    double Percentage);
