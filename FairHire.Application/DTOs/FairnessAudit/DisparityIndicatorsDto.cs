namespace FairHire.Application.DTOs.FairnessAudit;

public sealed record DisparityIndicatorsDto(
    Guid JobId,
    IReadOnlyCollection<string> Indicators,
    string Disclaimer);
