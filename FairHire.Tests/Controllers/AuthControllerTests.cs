using FairHire.API.Controllers;
using FairHire.API.Models.Requests;
using FairHire.API.Models.Responses;
using FairHire.Application.Common;
using FairHire.Application.DTOs.Authentication;
using FairHire.Application.Interfaces.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace FairHire.Tests.Controllers;

public sealed class AuthControllerTests
{
    [Fact]
    public async Task Login_WhenCredentialsAreInvalid_Returns401Problem()
    {
        var controller = CreateController(new FakeAuthenticationService
        {
            LoginResult = new LoginResult(false, "invalid_credentials", null, null)
        });

        var action = await controller.Login(
            new LoginApiRequest("user@example.com", "password"),
            CancellationToken.None);

        var result = Assert.IsType<ObjectResult>(action.Result);
        Assert.Equal(StatusCodes.Status401Unauthorized, result.StatusCode);
        var problem = Assert.IsType<ProblemDetails>(result.Value);
        Assert.Equal("invalid_credentials", problem.Extensions["code"]);
    }

    [Fact]
    public async Task Login_WhenCredentialsAreValid_ReturnsTokens()
    {
        var controller = CreateController(new FakeAuthenticationService
        {
            LoginResult = new LoginResult(
                true,
                null,
                null,
                new TokenPair(
                    "access-token",
                    DateTime.UtcNow.AddMinutes(15),
                    "refresh-token",
                    DateTime.UtcNow.AddDays(7)))
        });

        var action = await controller.Login(
            new LoginApiRequest("user@example.com", "password"),
            CancellationToken.None);

        var result = Assert.IsType<OkObjectResult>(action.Result);
        var response = Assert.IsType<TokenResponse>(result.Value);
        Assert.Equal("access-token", response.AccessToken);
        Assert.Equal("refresh-token", response.RefreshToken);
    }

    [Fact]
    public async Task Me_ReturnsUserAndRoles()
    {
        var userId = Guid.NewGuid();
        var controller = CreateController(new FakeAuthenticationService
        {
            CurrentUser = new AuthenticatedUser(
                userId,
                "user@example.com",
                "Test User",
                [AppRoles.Auditor, AppRoles.Admin],
                true)
        });
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = BlindScreeningControllerTests.CreatePrincipal(userId, "Auditor", "Admin")
            }
        };

        var action = await controller.Me(CancellationToken.None);

        var result = Assert.IsType<OkObjectResult>(action.Result);
        var response = Assert.IsType<AuthMeResponse>(result.Value);
        Assert.Equal(userId, response.UserId);
        Assert.Equal("user@example.com", response.Email);
        Assert.Contains("Auditor", response.Roles);
        Assert.Contains("Admin", response.Roles);
    }

    private static AuthController CreateController(IAuthenticationService authenticationService)
    {
        return new AuthController(authenticationService)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };
    }

    private sealed class FakeAuthenticationService : IAuthenticationService
    {
        public LoginResult LoginResult { get; init; } =
            new(false, "invalid_credentials", null, null);

        public AuthenticatedUser? CurrentUser { get; init; }

        public Task<LoginResult> LoginAsync(
            LoginRequest request,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(LoginResult);
        }

        public Task<RefreshTokenResult> RefreshAsync(
            RefreshTokenRequest request,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new RefreshTokenResult(false, "invalid_refresh_token", null));
        }

        public Task LogoutAsync(
            LogoutRequest request,
            CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }

        public Task ChangePasswordAsync(
            ChangePasswordRequest request,
            CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }

        public Task<AuthenticatedUser?> GetCurrentUserAsync(
            Guid userId,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(CurrentUser);
        }
    }
}
