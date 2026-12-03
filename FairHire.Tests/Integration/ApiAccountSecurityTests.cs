using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FairHire.API.Models.Requests;

namespace FairHire.Tests.Integration;

public sealed class ApiAccountSecurityTests
{
    [Fact]
    public async Task Refresh_RotatesToken_AndReuseRevokesReplacement()
    {
        using var factory = new ApiWebApplicationFactory();
        using var client = factory.CreateHttpsClient();
        var login = await LoginAsync(client, ApiWebApplicationFactory.AuditorEmail, ApiWebApplicationFactory.AuditorPassword);

        var firstRefresh = await client.PostAsJsonAsync(
            "/api/auth/refresh",
            new RefreshTokenApiRequest(login.RefreshToken));
        Assert.Equal(HttpStatusCode.OK, firstRefresh.StatusCode);
        var rotated = await ReadJsonAsync(firstRefresh);
        var replacement = rotated.GetProperty("refreshToken").GetString();
        Assert.False(string.IsNullOrWhiteSpace(replacement));
        Assert.NotEqual(login.RefreshToken, replacement);

        var reuse = await client.PostAsJsonAsync(
            "/api/auth/refresh",
            new RefreshTokenApiRequest(login.RefreshToken));
        Assert.Equal(HttpStatusCode.Unauthorized, reuse.StatusCode);

        var revokedReplacement = await client.PostAsJsonAsync(
            "/api/auth/refresh",
            new RefreshTokenApiRequest(replacement!));
        Assert.Equal(HttpStatusCode.Unauthorized, revokedReplacement.StatusCode);
        var problem = await ReadJsonAsync(revokedReplacement);
        Assert.Equal("invalid_refresh_token", problem.GetProperty("code").GetString());
    }

    [Fact]
    public async Task Logout_RevokesRefreshTokenButLeavesAccessTokenStatelessUntilExpiry()
    {
        using var factory = new ApiWebApplicationFactory();
        using var client = factory.CreateHttpsClient();
        var login = await LoginAsync(client, ApiWebApplicationFactory.AuditorEmail, ApiWebApplicationFactory.AuditorPassword);

        var logout = await client.PostAsJsonAsync(
            "/api/auth/logout",
            new LogoutApiRequest(login.RefreshToken));
        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);

        var refresh = await client.PostAsJsonAsync(
            "/api/auth/refresh",
            new RefreshTokenApiRequest(login.RefreshToken));
        Assert.Equal(HttpStatusCode.Unauthorized, refresh.StatusCode);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            login.AccessToken);
        var me = await client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
    }

    [Fact]
    public async Task ChangePassword_RevokesRefreshTokensAndRequiresNewPassword()
    {
        using var factory = new ApiWebApplicationFactory();
        using var client = factory.CreateHttpsClient();
        var login = await LoginAsync(client, ApiWebApplicationFactory.AuditorEmail, ApiWebApplicationFactory.AuditorPassword);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            login.AccessToken);

        const string newPassword = "FairHire!Changed123";
        var change = await client.PostAsJsonAsync(
            "/api/auth/change-password",
            new ChangePasswordApiRequest(ApiWebApplicationFactory.AuditorPassword, newPassword));

        Assert.Equal(HttpStatusCode.NoContent, change.StatusCode);

        var refresh = await client.PostAsJsonAsync(
            "/api/auth/refresh",
            new RefreshTokenApiRequest(login.RefreshToken));
        Assert.Equal(HttpStatusCode.Unauthorized, refresh.StatusCode);

        client.DefaultRequestHeaders.Authorization = null;
        var oldLogin = await client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginApiRequest(ApiWebApplicationFactory.AuditorEmail, ApiWebApplicationFactory.AuditorPassword));
        Assert.Equal(HttpStatusCode.Unauthorized, oldLogin.StatusCode);

        var newLogin = await client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginApiRequest(ApiWebApplicationFactory.AuditorEmail, newPassword));
        Assert.Equal(HttpStatusCode.OK, newLogin.StatusCode);
    }

    [Fact]
    public async Task ChangePassword_WithWrongCurrentPassword_ReturnsValidationProblem()
    {
        using var factory = new ApiWebApplicationFactory();
        using var client = factory.CreateHttpsClient();
        var login = await LoginAsync(client, ApiWebApplicationFactory.AuditorEmail, ApiWebApplicationFactory.AuditorPassword);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            login.AccessToken);

        var response = await client.PostAsJsonAsync(
            "/api/auth/change-password",
            new ChangePasswordApiRequest("WrongPassword!123", "FairHire!Changed123"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await ReadJsonAsync(response);
        Assert.True(problem.GetProperty("errors").TryGetProperty("currentPassword", out _));
    }

    [Fact]
    public async Task AdminCanCreateResetDeactivateAndReactivateUser()
    {
        using var factory = new ApiWebApplicationFactory();
        using var adminClient = CreateAdminClient(factory);
        const string email = "created@fairhire.test";
        const string initialPassword = "InitialPassword!123";
        const string resetPassword = "ResetPassword!456";

        var create = await adminClient.PostAsJsonAsync(
            "/api/users",
            new CreateUserApiRequest(email, "Created User", initialPassword, ["Auditor"]));

        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        var createdBody = await create.Content.ReadAsStringAsync();
        Assert.DoesNotContain(initialPassword, createdBody);
        Assert.DoesNotContain("passwordHash", createdBody, StringComparison.OrdinalIgnoreCase);
        var created = await ReadJsonAsync(create);
        var userId = created.GetProperty("id").GetGuid();

        using var userClient = factory.CreateHttpsClient();
        var firstLogin = await LoginAsync(userClient, email, initialPassword);
        Assert.False(string.IsNullOrWhiteSpace(firstLogin.RefreshToken));

        var reset = await adminClient.PostAsJsonAsync(
            $"/api/users/{userId}/reset-password",
            new ResetUserPasswordApiRequest(resetPassword));
        Assert.Equal(HttpStatusCode.NoContent, reset.StatusCode);

        var refreshAfterReset = await userClient.PostAsJsonAsync(
            "/api/auth/refresh",
            new RefreshTokenApiRequest(firstLogin.RefreshToken));
        Assert.Equal(HttpStatusCode.Unauthorized, refreshAfterReset.StatusCode);

        var deactivate = await adminClient.PatchAsJsonAsync(
            $"/api/users/{userId}/status",
            new UpdateUserStatusApiRequest(false));
        Assert.Equal(HttpStatusCode.OK, deactivate.StatusCode);
        var inactiveLogin = await LoginAsyncExpectFailure(userClient, email, resetPassword);
        Assert.Equal("invalid_credentials", inactiveLogin.GetProperty("code").GetString());

        var activate = await adminClient.PatchAsJsonAsync(
            $"/api/users/{userId}/status",
            new UpdateUserStatusApiRequest(true));
        Assert.Equal(HttpStatusCode.OK, activate.StatusCode);
        await LoginAsync(userClient, email, resetPassword);
    }

    [Fact]
    public async Task UsersResponse_DoesNotExposeCredentialsOrSensitiveIdentityData()
    {
        using var factory = new ApiWebApplicationFactory();
        using var adminClient = CreateAdminClient(factory);

        var response = await adminClient.GetAsync("/api/users");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("no-store", response.Headers.CacheControl?.ToString());
        var body = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("passwordHash", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("securityStamp", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(ApiWebApplicationFactory.AdminPassword, body);
        Assert.DoesNotContain(ApiWebApplicationFactory.AuditorPassword, body);
    }

    private static HttpClient CreateAdminClient(ApiWebApplicationFactory factory)
    {
        var client = factory.CreateHttpsClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            ApiWebApplicationFactory.CreateToken(factory.AdminUserId, "Admin"));

        return client;
    }

    private static async Task<JsonElement> LoginAsyncExpectFailure(
        HttpClient client,
        string email,
        string password)
    {
        client.DefaultRequestHeaders.Authorization = null;
        var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginApiRequest(email, password));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);

        return await ReadJsonAsync(response);
    }

    private static async Task<LoginTokens> LoginAsync(
        HttpClient client,
        string email,
        string password)
    {
        var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginApiRequest(email, password));
        response.EnsureSuccessStatusCode();
        var payload = await ReadJsonAsync(response);

        return new LoginTokens(
            payload.GetProperty("accessToken").GetString()!,
            payload.GetProperty("refreshToken").GetString()!);
    }

    private static async Task<JsonElement> ReadJsonAsync(HttpResponseMessage response)
    {
        var stream = await response.Content.ReadAsStreamAsync();

        return await JsonSerializer.DeserializeAsync<JsonElement>(stream);
    }

    private sealed record LoginTokens(string AccessToken, string RefreshToken);
}
