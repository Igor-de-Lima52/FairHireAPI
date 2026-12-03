namespace FairHire.API.Models.Requests;

public sealed record ChangePasswordApiRequest(string CurrentPassword, string NewPassword);
