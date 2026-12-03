namespace FairHire.Application.DTOs.BlindScreening;

public sealed record CreateBlindProfileRequest(
    Guid ApplicationId,
    Guid ActorId);
