using FairHire.Application.Common.Pagination;
using FairHire.Application.DTOs.Users;

namespace FairHire.Application.Interfaces.Services;

public interface IUserManagementService
{
    Task<PagedResult<UserDto>> GetUsersAsync(
        UserQuery query,
        CancellationToken cancellationToken = default);

    Task<UserDto> GetUserAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<UserDto> CreateUserAsync(
        CreateUserRequest request,
        CancellationToken cancellationToken = default);

    Task<UserDto> UpdateUserAsync(
        UpdateUserRequest request,
        CancellationToken cancellationToken = default);

    Task<UserDto> ReplaceRolesAsync(
        UpdateUserRolesRequest request,
        CancellationToken cancellationToken = default);

    Task<UserDto> SetStatusAsync(
        SetUserStatusRequest request,
        CancellationToken cancellationToken = default);

    Task ResetPasswordAsync(
        ResetUserPasswordRequest request,
        CancellationToken cancellationToken = default);
}
