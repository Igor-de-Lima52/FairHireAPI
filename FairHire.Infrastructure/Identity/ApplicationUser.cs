using Microsoft.AspNetCore.Identity;

namespace FairHire.Infrastructure.Identity;

public sealed class ApplicationUser : IdentityUser<Guid>
{
    public ApplicationUser()
    {
        Id = Guid.NewGuid();
        IsActive = true;
        CreatedAtUtc = DateTime.UtcNow;
        DisplayName = string.Empty;
    }

    public ApplicationUser(string email, string displayName)
        : this()
    {
        Email = email;
        UserName = email;
        DisplayName = displayName;
    }

    public string DisplayName { get; private set; }

    public bool IsActive { get; private set; }

    public DateTime CreatedAtUtc { get; private set; }

    public DateTime? LastLoginAtUtc { get; private set; }

    public DateTime? DeactivatedAtUtc { get; private set; }

    public void UpdateDisplayName(string displayName)
    {
        DisplayName = displayName;
    }

    public void MarkLoggedIn(DateTime timestampUtc)
    {
        LastLoginAtUtc = timestampUtc;
    }

    public void SetActive(bool isActive, DateTime timestampUtc)
    {
        IsActive = isActive;
        DeactivatedAtUtc = isActive ? null : timestampUtc;
    }
}
