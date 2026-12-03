using FairHire.Domain.Enums;

namespace FairHire.API.Models.Requests;

public sealed record AdvanceStageApiRequest(
    ApplicationStage NewStage,
    string? Reason = null,
    string? Notes = null);
