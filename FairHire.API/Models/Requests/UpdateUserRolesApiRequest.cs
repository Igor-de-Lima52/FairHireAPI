namespace FairHire.API.Models.Requests;

public sealed record UpdateUserRolesApiRequest(IReadOnlyCollection<string> Roles);
