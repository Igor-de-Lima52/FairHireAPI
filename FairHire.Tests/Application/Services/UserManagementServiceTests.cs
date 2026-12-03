using FairHire.Application.Common;
using FairHire.Application.Common.Exceptions;
using FairHire.Application.Common.Pagination;
using FairHire.Application.DTOs.Users;
using FairHire.Application.Services;
using FairHire.Application.Validators.FairnessAudit;
using FairHire.Application.Validators.Users;
using FairHire.Tests.Helpers;

namespace FairHire.Tests.Application.Services;

public sealed class UserManagementServiceTests
{
    [Fact]
    public async Task GetUsers_ValidatesQueryAndMapsPagedResult()
    {
        var store = new FakeUserAccountStore
        {
            PagedResult = new PagedResult<UserAccountRecord>(
                [FakeUserAccountStore.CreateRecord(email: "one@fairhire.test")],
                2,
                10,
                11)
        };
        var service = CreateService(store);
        var query = new UserQuery(2, 10, "one", true, AppRoles.Auditor);

        var result = await service.GetUsersAsync(query);

        Assert.Same(query, store.LastQuery);
        Assert.Equal(2, result.Page);
        Assert.Equal(10, result.PageSize);
        Assert.Equal(11, result.TotalItems);
        Assert.Single(result.Items);
        Assert.Equal("one@fairhire.test", result.Items.Single().Email);
    }

    [Fact]
    public async Task GetUsers_WithInvalidPagination_ThrowsValidationException()
    {
        var service = CreateService(new FakeUserAccountStore());

        await Assert.ThrowsAsync<ValidationException>(() =>
            service.GetUsersAsync(new UserQuery(0, 101)));
    }

    [Fact]
    public async Task GetUser_WhenMissing_ThrowsNotFound()
    {
        var service = CreateService(new FakeUserAccountStore());
        var userId = Guid.NewGuid();

        var exception = await Assert.ThrowsAsync<NotFoundException>(() => service.GetUserAsync(userId));

        Assert.Contains(userId.ToString(), exception.Message);
    }

    [Fact]
    public async Task CreateUser_TrimsDisplayNameNormalizesRolesAndWritesAuditLog()
    {
        var actorId = Guid.NewGuid();
        var store = new FakeUserAccountStore
        {
            CreateResult = FakeUserAccountStore.CreateRecord(
                email: "new@fairhire.test",
                displayName: "New User",
                roles: [AppRoles.Admin, AppRoles.Auditor])
        };
        var auditRepository = new FakeAuditLogRepository();
        var unitOfWork = new FakeUnitOfWork();
        var service = CreateService(store, auditLogRepository: auditRepository, unitOfWork: unitOfWork);

        var result = await service.CreateUserAsync(new CreateUserRequest(
            actorId,
            "new@fairhire.test",
            "  New User  ",
            "InitialPass!123",
            [AppRoles.Auditor, AppRoles.Admin]));

        Assert.Equal("new@fairhire.test", store.LastCreatedEmail);
        Assert.Equal("New User", store.LastCreatedDisplayName);
        Assert.Equal("InitialPass!123", store.LastCreatedPassword);
        Assert.Equal([AppRoles.Admin, AppRoles.Auditor], store.LastCreatedRoles!);
        Assert.Equal("new@fairhire.test", result.Email);
        var auditLog = Assert.Single(auditRepository.AuditLogs);
        Assert.Equal(actorId, auditLog.ActorId);
        Assert.Equal("UserCreated", auditLog.Action);
        Assert.Equal(result.Id, auditLog.EntityId);
        Assert.Equal(1, unitOfWork.SaveChangesCount);
    }

    [Fact]
    public async Task CreateUser_WithDuplicateRoles_ThrowsValidationException()
    {
        var service = CreateService(new FakeUserAccountStore());

        await Assert.ThrowsAsync<ValidationException>(() =>
            service.CreateUserAsync(new CreateUserRequest(
                Guid.NewGuid(),
                "new@fairhire.test",
                "New User",
                "InitialPass!123",
                [AppRoles.Auditor, AppRoles.Auditor])));
    }

    [Fact]
    public async Task UpdateUser_WhenMissing_ThrowsNotFound()
    {
        var service = CreateService(new FakeUserAccountStore());

        await Assert.ThrowsAsync<NotFoundException>(() =>
            service.UpdateUserAsync(new UpdateUserRequest(
                Guid.NewGuid(),
                Guid.NewGuid(),
                "Updated")));
    }

    [Fact]
    public async Task UpdateUser_WhenSuccessful_TrimsDisplayNameAndWritesAuditLog()
    {
        var actorId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var store = new FakeUserAccountStore
        {
            FindByIdResult = FakeUserAccountStore.CreateRecord(userId),
            UpdateDisplayNameResult = FakeUserAccountStore.CreateRecord(userId, displayName: "Updated")
        };
        var auditRepository = new FakeAuditLogRepository();
        var service = CreateService(store, auditLogRepository: auditRepository);

        var result = await service.UpdateUserAsync(new UpdateUserRequest(
            actorId,
            userId,
            "  Updated  "));

        Assert.Equal("Updated", store.LastUpdatedDisplayName);
        Assert.Equal("Updated", result.DisplayName);
        var auditLog = Assert.Single(auditRepository.AuditLogs);
        Assert.Equal("UserUpdated", auditLog.Action);
        Assert.Equal(actorId, auditLog.ActorId);
    }

    [Fact]
    public async Task ReplaceRoles_WhenRemovingOwnAdminRole_ThrowsConflict()
    {
        var userId = Guid.NewGuid();
        var store = new FakeUserAccountStore
        {
            FindByIdResult = FakeUserAccountStore.CreateRecord(userId, roles: [AppRoles.Admin])
        };
        var service = CreateService(store);

        await Assert.ThrowsAsync<ConflictException>(() =>
            service.ReplaceRolesAsync(new UpdateUserRolesRequest(
                userId,
                userId,
                [AppRoles.Auditor])));
        Assert.Null(store.LastReplacedRolesUserId);
    }

    [Fact]
    public async Task ReplaceRoles_WhenRemovingLastActiveAdminRole_ThrowsConflict()
    {
        var actorId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var store = new FakeUserAccountStore
        {
            FindByIdResult = FakeUserAccountStore.CreateRecord(userId, roles: [AppRoles.Admin]),
            IsLastActiveAdminResult = true
        };
        var service = CreateService(store);

        await Assert.ThrowsAsync<ConflictException>(() =>
            service.ReplaceRolesAsync(new UpdateUserRolesRequest(
                actorId,
                userId,
                [AppRoles.HRManager])));
        Assert.Null(store.LastReplacedRolesUserId);
    }

    [Fact]
    public async Task ReplaceRoles_WhenSuccessful_RevokesTokensAndWritesAuditLog()
    {
        var actorId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var store = new FakeUserAccountStore
        {
            FindByIdResult = FakeUserAccountStore.CreateRecord(userId, roles: [AppRoles.Auditor]),
            ReplaceRolesResult = FakeUserAccountStore.CreateRecord(
                userId,
                roles: [AppRoles.Admin, AppRoles.Auditor])
        };
        var refreshStore = new FakeRefreshTokenStore();
        var auditRepository = new FakeAuditLogRepository();
        var service = CreateService(store, refreshStore, auditRepository);

        var result = await service.ReplaceRolesAsync(new UpdateUserRolesRequest(
            actorId,
            userId,
            [AppRoles.Auditor, AppRoles.Admin]));

        Assert.Equal([AppRoles.Admin, AppRoles.Auditor], store.LastReplacedRoles!);
        Assert.Equal(2, result.Roles.Count);
        var revoke = Assert.Single(refreshStore.RevokeAllCalls);
        Assert.Equal(userId, revoke.UserId);
        Assert.Equal("RolesChanged", revoke.Reason);
        var auditLog = Assert.Single(auditRepository.AuditLogs);
        Assert.Equal("UserRolesChanged", auditLog.Action);
    }

    [Fact]
    public async Task SetStatus_WhenDeactivatingOwnAccount_ThrowsConflict()
    {
        var userId = Guid.NewGuid();
        var store = new FakeUserAccountStore
        {
            FindByIdResult = FakeUserAccountStore.CreateRecord(userId)
        };
        var service = CreateService(store);

        await Assert.ThrowsAsync<ConflictException>(() =>
            service.SetStatusAsync(new SetUserStatusRequest(userId, userId, false)));
        Assert.Null(store.LastSetActiveUserId);
    }

    [Fact]
    public async Task SetStatus_WhenDeactivatingLastActiveAdmin_ThrowsConflict()
    {
        var actorId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var store = new FakeUserAccountStore
        {
            FindByIdResult = FakeUserAccountStore.CreateRecord(userId, roles: [AppRoles.Admin]),
            IsLastActiveAdminResult = true
        };
        var service = CreateService(store);

        await Assert.ThrowsAsync<ConflictException>(() =>
            service.SetStatusAsync(new SetUserStatusRequest(actorId, userId, false)));
        Assert.Null(store.LastSetActiveUserId);
    }

    [Fact]
    public async Task SetStatus_WhenDeactivatingUser_RevokesTokensAndWritesAuditLog()
    {
        var actorId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var store = new FakeUserAccountStore
        {
            FindByIdResult = FakeUserAccountStore.CreateRecord(userId),
            SetActiveResult = FakeUserAccountStore.CreateRecord(userId, isActive: false)
        };
        var refreshStore = new FakeRefreshTokenStore();
        var auditRepository = new FakeAuditLogRepository();
        var service = CreateService(store, refreshStore, auditRepository);

        await service.SetStatusAsync(new SetUserStatusRequest(actorId, userId, false));

        Assert.False(store.LastSetActiveValue);
        var revoke = Assert.Single(refreshStore.RevokeAllCalls);
        Assert.Equal("AccountDeactivated", revoke.Reason);
        var auditLog = Assert.Single(auditRepository.AuditLogs);
        Assert.Equal("UserDeactivated", auditLog.Action);
    }

    [Fact]
    public async Task SetStatus_WhenActivatingUser_DoesNotRevokeTokens()
    {
        var actorId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var store = new FakeUserAccountStore
        {
            FindByIdResult = FakeUserAccountStore.CreateRecord(userId, isActive: false),
            SetActiveResult = FakeUserAccountStore.CreateRecord(userId, isActive: true)
        };
        var refreshStore = new FakeRefreshTokenStore();
        var service = CreateService(store, refreshStore);

        await service.SetStatusAsync(new SetUserStatusRequest(actorId, userId, true));

        Assert.True(store.LastSetActiveValue);
        Assert.Empty(refreshStore.RevokeAllCalls);
    }

    [Fact]
    public async Task ResetPassword_WhenMissing_ThrowsNotFound()
    {
        var service = CreateService(new FakeUserAccountStore());

        await Assert.ThrowsAsync<NotFoundException>(() =>
            service.ResetPasswordAsync(new ResetUserPasswordRequest(
                Guid.NewGuid(),
                Guid.NewGuid(),
                "NewPassword!456")));
    }

    [Fact]
    public async Task ResetPassword_WhenSuccessful_RevokesTokensAndWritesAuditLog()
    {
        var actorId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var store = new FakeUserAccountStore
        {
            FindByIdResult = FakeUserAccountStore.CreateRecord(userId)
        };
        var refreshStore = new FakeRefreshTokenStore();
        var auditRepository = new FakeAuditLogRepository();
        var service = CreateService(store, refreshStore, auditRepository);

        await service.ResetPasswordAsync(new ResetUserPasswordRequest(
            actorId,
            userId,
            "NewPassword!456"));

        Assert.Equal(userId, store.LastResetPasswordUserId);
        Assert.Equal("NewPassword!456", store.LastResetPassword);
        var revoke = Assert.Single(refreshStore.RevokeAllCalls);
        Assert.Equal("PasswordReset", revoke.Reason);
        var auditLog = Assert.Single(auditRepository.AuditLogs);
        Assert.Equal("UserPasswordReset", auditLog.Action);
        Assert.DoesNotContain("NewPassword!456", auditLog.Details);
    }

    private static UserManagementService CreateService(
        FakeUserAccountStore store,
        FakeRefreshTokenStore? refreshStore = null,
        FakeAuditLogRepository? auditLogRepository = null,
        FakeUnitOfWork? unitOfWork = null)
    {
        return new UserManagementService(
            store,
            refreshStore ?? new FakeRefreshTokenStore(),
            auditLogRepository ?? new FakeAuditLogRepository(),
            unitOfWork ?? new FakeUnitOfWork(),
            new UserQueryValidator(),
            new CreateUserRequestValidator(),
            new UpdateUserRequestValidator(),
            new UpdateUserRolesRequestValidator(),
            new SetUserStatusRequestValidator(),
            new ResetUserPasswordRequestValidator());
    }
}
