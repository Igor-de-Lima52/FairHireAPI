using FairHire.Application.Common;
using FairHire.Application.Common.Exceptions;
using FairHire.Application.Common.Pagination;
using FairHire.Application.DTOs.Users;
using FairHire.Application.Interfaces.Services;
using FairHire.Infrastructure.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace FairHire.Infrastructure.Identity;

public sealed class UserAccountStore : IUserAccountStore
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<ApplicationRole> _roleManager;
    private readonly FairHireDbContext _context;

    public UserAccountStore(
        UserManager<ApplicationUser> userManager,
        RoleManager<ApplicationRole> roleManager,
        FairHireDbContext context)
    {
        ArgumentNullException.ThrowIfNull(userManager);
        ArgumentNullException.ThrowIfNull(roleManager);
        ArgumentNullException.ThrowIfNull(context);

        _userManager = userManager;
        _roleManager = roleManager;
        _context = context;
    }

    public async Task<CredentialVerificationResult> VerifyCredentialsAsync(
        string email,
        string password,
        CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByEmailAsync(email);

        if (user is null)
        {
            return new CredentialVerificationResult(CredentialVerificationStatus.InvalidCredentials, null);
        }

        if (!user.IsActive)
        {
            var inactiveRoles = await _userManager.GetRolesAsync(user);
            return new CredentialVerificationResult(
                CredentialVerificationStatus.Inactive,
                ToRecord(user, inactiveRoles));
        }

        if (await _userManager.IsLockedOutAsync(user))
        {
            return new CredentialVerificationResult(CredentialVerificationStatus.LockedOut, null);
        }

        var passwordIsValid = await _userManager.CheckPasswordAsync(user, password);

        if (passwordIsValid)
        {
            await _userManager.ResetAccessFailedCountAsync(user);

            var roles = await _userManager.GetRolesAsync(user);
            return new CredentialVerificationResult(
                CredentialVerificationStatus.Success,
                ToRecord(user, roles));
        }

        await _userManager.AccessFailedAsync(user);

        if (await _userManager.IsLockedOutAsync(user))
        {
            return new CredentialVerificationResult(CredentialVerificationStatus.LockedOut, null);
        }

        return new CredentialVerificationResult(CredentialVerificationStatus.InvalidCredentials, null);
    }

    public async Task<UserAccountRecord?> FindByIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());

        if (user is null)
        {
            return null;
        }

        var roles = await _userManager.GetRolesAsync(user);
        return ToRecord(user, roles);
    }

    public async Task UpdateLastLoginAsync(
        Guid userId,
        DateTime timestampUtc,
        CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());

        if (user is null)
        {
            return;
        }

        user.MarkLoggedIn(timestampUtc);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<PagedResult<UserAccountRecord>> GetPagedAsync(
        UserQuery query,
        CancellationToken cancellationToken = default)
    {
        var users = _context.Users.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim();
            var pattern = $"%{search}%";

            users = users.Where(user =>
                EF.Functions.Like(user.Email!, pattern) ||
                EF.Functions.Like(user.DisplayName, pattern));
        }

        if (query.IsActive.HasValue)
        {
            users = users.Where(user => user.IsActive == query.IsActive.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Role))
        {
            var roleName = query.Role.Trim().ToUpperInvariant();

            users =
                from user in users
                join userRole in _context.UserRoles on user.Id equals userRole.UserId
                join role in _context.Roles on userRole.RoleId equals role.Id
                where role.NormalizedName == roleName
                select user;
        }

        var totalItems = await users.CountAsync(cancellationToken);
        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize < 1 ? 20 : Math.Min(query.PageSize, 100);

        var items = await users
            .OrderBy(user => user.Email)
            .ThenBy(user => user.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var userIds = items.Select(user => user.Id).ToArray();
        var roleRows = await (
                from userRole in _context.UserRoles.AsNoTracking()
                join role in _context.Roles.AsNoTracking() on userRole.RoleId equals role.Id
                where userIds.Contains(userRole.UserId)
                select new { userRole.UserId, RoleName = role.Name })
            .ToListAsync(cancellationToken);

        var roleLookup = roleRows
            .Where(row => row.RoleName is not null)
            .GroupBy(row => row.UserId)
            .ToDictionary(
                group => group.Key,
                group => (IReadOnlyCollection<string>)group
                    .Select(row => row.RoleName!)
                    .OrderBy(role => role, StringComparer.Ordinal)
                    .ToArray());

        var records = items
            .Select(user => ToRecord(
                user,
                roleLookup.TryGetValue(user.Id, out var roles) ? roles : []))
            .ToArray();

        return new PagedResult<UserAccountRecord>(records, page, pageSize, totalItems);
    }

    public async Task<UserAccountRecord> CreateAsync(
        string email,
        string displayName,
        string password,
        IReadOnlyCollection<string> roles,
        CancellationToken cancellationToken = default)
    {
        var normalizedRoles = roles
            .Select(role => role.Trim())
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        await EnsureRolesExistAsync(normalizedRoles);

        if (await _userManager.FindByEmailAsync(email) is not null)
        {
            throw new ConflictException("A user with this email already exists.");
        }

        var user = new ApplicationUser(email, displayName);
        var createResult = await _userManager.CreateAsync(user, password);

        if (!createResult.Succeeded)
        {
            throw ToValidationException(createResult);
        }

        var roleResult = await _userManager.AddToRolesAsync(user, normalizedRoles);

        if (!roleResult.Succeeded)
        {
            await _userManager.DeleteAsync(user);
            throw ToValidationException(roleResult);
        }

        return ToRecord(user, normalizedRoles);
    }

    public async Task<UserAccountRecord> UpdateDisplayNameAsync(
        Guid userId,
        string displayName,
        CancellationToken cancellationToken = default)
    {
        var user = await GetRequiredUserAsync(userId);

        user.UpdateDisplayName(displayName);
        var result = await _userManager.UpdateAsync(user);

        if (!result.Succeeded)
        {
            throw ToValidationException(result);
        }

        var roles = await _userManager.GetRolesAsync(user);
        return ToRecord(user, roles);
    }

    public async Task<UserAccountRecord> ReplaceRolesAsync(
        Guid userId,
        IReadOnlyCollection<string> roles,
        CancellationToken cancellationToken = default)
    {
        var normalizedRoles = roles
            .Select(role => role.Trim())
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        await EnsureRolesExistAsync(normalizedRoles);

        var user = await GetRequiredUserAsync(userId);
        var currentRoles = await _userManager.GetRolesAsync(user);

        var rolesToAdd = normalizedRoles
            .Except(currentRoles, StringComparer.Ordinal)
            .ToArray();
        var rolesToRemove = currentRoles
            .Except(normalizedRoles, StringComparer.Ordinal)
            .ToArray();

        if (rolesToAdd.Length > 0)
        {
            var addResult = await _userManager.AddToRolesAsync(user, rolesToAdd);

            if (!addResult.Succeeded)
            {
                throw ToValidationException(addResult);
            }
        }

        if (rolesToRemove.Length > 0)
        {
            var removeResult = await _userManager.RemoveFromRolesAsync(user, rolesToRemove);

            if (!removeResult.Succeeded)
            {
                throw ToValidationException(removeResult);
            }
        }

        return ToRecord(user, normalizedRoles);
    }

    public async Task<UserAccountRecord> SetActiveAsync(
        Guid userId,
        bool isActive,
        CancellationToken cancellationToken = default)
    {
        var user = await GetRequiredUserAsync(userId);

        user.SetActive(isActive, DateTime.UtcNow);
        var result = await _userManager.UpdateAsync(user);

        if (!result.Succeeded)
        {
            throw ToValidationException(result);
        }

        var roles = await _userManager.GetRolesAsync(user);
        return ToRecord(user, roles);
    }

    public async Task ResetPasswordAsync(
        Guid userId,
        string newPassword,
        CancellationToken cancellationToken = default)
    {
        var user = await GetRequiredUserAsync(userId);

        foreach (var passwordValidator in _userManager.PasswordValidators)
        {
            var validationResult = await passwordValidator.ValidateAsync(_userManager, user, newPassword);

            if (!validationResult.Succeeded)
            {
                throw ToValidationException(validationResult);
            }
        }

        var removeResult = await _userManager.RemovePasswordAsync(user);

        if (!removeResult.Succeeded)
        {
            throw ToValidationException(removeResult);
        }

        var addResult = await _userManager.AddPasswordAsync(user, newPassword);

        if (!addResult.Succeeded)
        {
            throw ToValidationException(addResult);
        }
    }

    public async Task<bool> ChangePasswordAsync(
        Guid userId,
        string currentPassword,
        string newPassword,
        CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());

        if (user is null)
        {
            return false;
        }

        var result = await _userManager.ChangePasswordAsync(user, currentPassword, newPassword);
        return result.Succeeded;
    }

    public async Task<int> CountActiveAdminsAsync(CancellationToken cancellationToken = default)
    {
        var adminRoleName = AppRoles.Admin.ToUpperInvariant();

        return await (
                from user in _context.Users.AsNoTracking()
                join userRole in _context.UserRoles.AsNoTracking() on user.Id equals userRole.UserId
                join role in _context.Roles.AsNoTracking() on userRole.RoleId equals role.Id
                where user.IsActive && role.NormalizedName == adminRoleName
                select user.Id)
            .Distinct()
            .CountAsync(cancellationToken);
    }

    public async Task<bool> IsLastActiveAdminAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        if (await CountActiveAdminsAsync(cancellationToken) > 1)
        {
            return false;
        }

        var user = await FindByIdAsync(userId, cancellationToken);

        return user is not null &&
               user.IsActive &&
               user.Roles.Contains(AppRoles.Admin, StringComparer.Ordinal);
    }

    private async Task<ApplicationUser> GetRequiredUserAsync(Guid userId)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());

        if (user is null)
        {
            throw new NotFoundException("User", userId);
        }

        return user;
    }

    private async Task EnsureRolesExistAsync(IEnumerable<string> roles)
    {
        var invalidRoles = new List<string>();

        foreach (var role in roles)
        {
            if (!await _roleManager.RoleExistsAsync(role))
            {
                invalidRoles.Add(role);
            }
        }

        if (invalidRoles.Count > 0)
        {
            throw new ValidationException(
                "One or more roles are not recognized.",
                new Dictionary<string, string[]>
                {
                    ["roles"] = [$"Unknown roles: {string.Join(", ", invalidRoles)}."]
                });
        }
    }

    private static UserAccountRecord ToRecord(
        ApplicationUser user,
        IEnumerable<string> roles)
    {
        return new UserAccountRecord(
            user.Id,
            user.Email ?? string.Empty,
            user.DisplayName,
            user.IsActive,
            roles.OrderBy(role => role, StringComparer.Ordinal).ToArray(),
            user.CreatedAtUtc,
            user.LastLoginAtUtc,
            user.DeactivatedAtUtc);
    }

    private static ValidationException ToValidationException(IdentityResult result)
    {
        var errors = result.Errors
            .Select(error => error.Description)
            .ToArray();

        return new ValidationException(
            "The identity operation failed.",
            new Dictionary<string, string[]>
            {
                ["identity"] = errors.Length == 0 ? ["The identity operation failed."] : errors
            });
    }
}
