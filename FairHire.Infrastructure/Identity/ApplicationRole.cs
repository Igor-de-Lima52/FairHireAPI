using Microsoft.AspNetCore.Identity;

namespace FairHire.Infrastructure.Identity;

public sealed class ApplicationRole : IdentityRole<Guid>
{
    public ApplicationRole()
    {
        Id = Guid.NewGuid();
    }

    public ApplicationRole(string roleName)
        : this()
    {
        Name = roleName;
        NormalizedName = roleName.ToUpperInvariant();
    }
}
