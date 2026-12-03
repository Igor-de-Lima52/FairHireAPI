namespace FairHire.Application.Common;

public static class AppRoles
{
    public const string Recruiter = "Recruiter";
    public const string HRManager = "HRManager";
    public const string Auditor = "Auditor";
    public const string Admin = "Admin";

    public static IReadOnlyCollection<string> All { get; } =
    [
        Recruiter,
        HRManager,
        Auditor,
        Admin
    ];

    public static bool IsValid(string role)
    {
        return All.Contains(role, StringComparer.Ordinal);
    }
}
