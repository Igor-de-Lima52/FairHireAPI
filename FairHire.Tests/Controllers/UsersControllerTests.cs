using FairHire.API.Controllers;
using FairHire.API.Models.Requests;
using FairHire.Application.Common;
using FairHire.Application.Common.Pagination;
using FairHire.Application.DTOs.Users;
using FairHire.Application.Interfaces.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace FairHire.Tests.Controllers;

public sealed class UsersControllerTests
{
    [Fact]
    public async Task GetUsers_ReturnsOkWithPagedResult()
    {
        var service = new FakeUserManagementService
        {
            UsersResult = new PagedResult<UserDto>(
                [CreateUser()],
                1,
                20,
                1)
        };
        var controller = CreateController(service);

        var action = await controller.GetUsers(1, 20, "test", true, AppRoles.Auditor, CancellationToken.None);

        var result = Assert.IsType<OkObjectResult>(action);
        var payload = Assert.IsType<PagedResult<UserDto>>(result.Value);
        Assert.Single(payload.Items);
        Assert.Equal("test", service.LastQuery!.Search);
        Assert.True(service.LastQuery.IsActive);
        Assert.Equal(AppRoles.Auditor, service.LastQuery.Role);
    }

    [Fact]
    public async Task GetById_WhenMissing_ReturnsNotFoundProblem()
    {
        var controller = CreateController(new FakeUserManagementService
        {
            UserResult = null
        });
        controller.HttpContext.Request.Path = "/api/users/missing";

        var action = await controller.GetById(Guid.NewGuid(), CancellationToken.None);

        var result = Assert.IsType<ObjectResult>(action.Result);
        Assert.Equal(StatusCodes.Status404NotFound, result.StatusCode);
        var problem = Assert.IsType<ProblemDetails>(result.Value);
        Assert.Equal("user_not_found", problem.Extensions["code"]);
    }

    [Fact]
    public async Task Create_UsesActorFromClaimsAndReturnsCreatedAtAction()
    {
        var actorId = Guid.NewGuid();
        var created = CreateUser();
        var service = new FakeUserManagementService { UserResult = created };
        var controller = CreateController(service, actorId);

        var action = await controller.Create(
            new CreateUserApiRequest(
                "new@fairhire.test",
                "New User",
                "InitialPass!123",
                [AppRoles.Auditor]),
            CancellationToken.None);

        var result = Assert.IsType<CreatedAtActionResult>(action.Result);
        Assert.Equal(nameof(UsersController.GetById), result.ActionName);
        Assert.Equal(created, result.Value);
        Assert.Equal(actorId, service.LastCreateRequest!.ActorId);
    }

    [Fact]
    public async Task Update_WhenMissing_ReturnsNotFoundProblem()
    {
        var controller = CreateController(new FakeUserManagementService { UserResult = null });
        controller.HttpContext.Request.Path = "/api/users/missing";

        var action = await controller.Update(
            Guid.NewGuid(),
            new UpdateUserApiRequest("Updated"),
            CancellationToken.None);

        var result = Assert.IsType<ObjectResult>(action.Result);
        Assert.Equal(StatusCodes.Status404NotFound, result.StatusCode);
    }

    [Fact]
    public async Task UpdateRoles_UsesRouteAndActorAndReturnsOk()
    {
        var actorId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var service = new FakeUserManagementService();
        var controller = CreateController(service, actorId);

        var action = await controller.UpdateRoles(
            userId,
            new UpdateUserRolesApiRequest([AppRoles.HRManager]),
            CancellationToken.None);

        Assert.IsType<OkObjectResult>(action.Result);
        Assert.Equal(actorId, service.LastRolesRequest!.ActorId);
        Assert.Equal(userId, service.LastRolesRequest.UserId);
        Assert.Equal([AppRoles.HRManager], service.LastRolesRequest.Roles);
    }

    [Fact]
    public async Task UpdateStatus_UsesRouteAndActorAndReturnsOk()
    {
        var actorId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var service = new FakeUserManagementService();
        var controller = CreateController(service, actorId);

        var action = await controller.UpdateStatus(
            userId,
            new UpdateUserStatusApiRequest(false),
            CancellationToken.None);

        Assert.IsType<OkObjectResult>(action.Result);
        Assert.Equal(actorId, service.LastStatusRequest!.ActorId);
        Assert.Equal(userId, service.LastStatusRequest.UserId);
        Assert.False(service.LastStatusRequest.IsActive);
    }

    [Fact]
    public async Task ResetPassword_WhenSuccessful_ReturnsNoContent()
    {
        var actorId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var service = new FakeUserManagementService();
        var controller = CreateController(service, actorId);

        var result = await controller.ResetPassword(
            userId,
            new ResetUserPasswordApiRequest("NewPassword!456"),
            CancellationToken.None);

        Assert.IsType<NoContentResult>(result);
        Assert.Equal(actorId, service.LastResetRequest!.ActorId);
        Assert.Equal(userId, service.LastResetRequest.UserId);
        Assert.Equal("NewPassword!456", service.LastResetRequest.NewPassword);
    }

    private static UsersController CreateController(
        IUserManagementService service,
        Guid? actorId = null)
    {
        var context = new DefaultHttpContext
        {
            User = BlindScreeningControllerTests.CreatePrincipal(actorId ?? Guid.NewGuid(), AppRoles.Admin)
        };

        return new UsersController(service)
        {
            ControllerContext = new ControllerContext { HttpContext = context }
        };
    }

    private static UserDto CreateUser(Guid? id = null)
    {
        return new UserDto(
            id ?? Guid.NewGuid(),
            "user@fairhire.test",
            "Test User",
            true,
            [AppRoles.Auditor],
            DateTime.UtcNow,
            null,
            null);
    }

    private sealed class FakeUserManagementService : IUserManagementService
    {
        public PagedResult<UserDto> UsersResult { get; set; } =
            new(Array.Empty<UserDto>(), 1, 20, 0);

        public UserDto? UserResult { get; set; } = CreateUser();

        public UserQuery? LastQuery { get; private set; }

        public CreateUserRequest? LastCreateRequest { get; private set; }

        public UpdateUserRolesRequest? LastRolesRequest { get; private set; }

        public SetUserStatusRequest? LastStatusRequest { get; private set; }

        public ResetUserPasswordRequest? LastResetRequest { get; private set; }

        public Task<PagedResult<UserDto>> GetUsersAsync(
            UserQuery query,
            CancellationToken cancellationToken = default)
        {
            LastQuery = query;
            return Task.FromResult(UsersResult);
        }

        public Task<UserDto> GetUserAsync(
            Guid userId,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(UserResult!);
        }

        public Task<UserDto> CreateUserAsync(
            CreateUserRequest request,
            CancellationToken cancellationToken = default)
        {
            LastCreateRequest = request;
            return Task.FromResult(UserResult!);
        }

        public Task<UserDto> UpdateUserAsync(
            UpdateUserRequest request,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(UserResult!);
        }

        public Task<UserDto> ReplaceRolesAsync(
            UpdateUserRolesRequest request,
            CancellationToken cancellationToken = default)
        {
            LastRolesRequest = request;
            return Task.FromResult(CreateUser());
        }

        public Task<UserDto> SetStatusAsync(
            SetUserStatusRequest request,
            CancellationToken cancellationToken = default)
        {
            LastStatusRequest = request;
            return Task.FromResult(CreateUser());
        }

        public Task ResetPasswordAsync(
            ResetUserPasswordRequest request,
            CancellationToken cancellationToken = default)
        {
            LastResetRequest = request;
            return Task.CompletedTask;
        }
    }
}
