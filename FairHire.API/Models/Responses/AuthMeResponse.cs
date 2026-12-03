namespace FairHire.API.Models.Responses;

public sealed record AuthMeResponse(
    Guid UserId,
    string Email,
    string DisplayName,
    IReadOnlyCollection<string> Roles,
    bool IsActive);
