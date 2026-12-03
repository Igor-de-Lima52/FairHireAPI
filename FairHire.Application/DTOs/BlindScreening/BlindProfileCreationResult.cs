using FairHire.Domain.Enums;

namespace FairHire.Application.DTOs.BlindScreening;

public sealed record BlindProfileCreationResult(BlindProfileDto Profile, bool WasCreated);
