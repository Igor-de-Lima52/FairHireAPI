namespace FairHire.API.Models.Requests;

public sealed record CreateCriterionApiRequest(
    string Name,
    decimal Weight,
    string? Description,
    bool IsActive = true);
