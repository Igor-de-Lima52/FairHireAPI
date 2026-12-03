namespace FairHire.API.Models.Requests;

public sealed record UpdateCriterionApiRequest(
    string Name,
    decimal Weight,
    string? Description,
    bool IsActive);
