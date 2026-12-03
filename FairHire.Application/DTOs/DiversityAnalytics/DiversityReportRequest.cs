using FairHire.Domain.Enums;

namespace FairHire.Application.DTOs.DiversityAnalytics;

public sealed record DiversityReportRequest(
    Guid JobId,
    int Page = 1,
    int PageSize = 20,
    ApplicationStage? Stage = null);
