namespace FairHire.API.Models.Requests;

public sealed record CreateUserApiRequest(
    string Email,
    string DisplayName,
    string Password,
    IReadOnlyCollection<string> Roles);
