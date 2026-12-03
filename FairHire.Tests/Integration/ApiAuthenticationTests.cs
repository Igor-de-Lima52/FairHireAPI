using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FairHire.API.Models.Requests;

namespace FairHire.Tests.Integration;

public sealed class ApiAuthenticationTests
{
    [Fact]
    public async Task Me_WithoutToken_ReturnsUnauthorized()
    {
        using var factory = new ApiWebApplicationFactory();
        using var client = factory.CreateHttpsClient();

        var response = await client.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.True(response.Headers.Contains("X-Content-Type-Options"));
        Assert.True(response.Headers.Contains("X-Frame-Options"));
        Assert.True(response.Headers.Contains("Referrer-Policy"));
        Assert.True(response.Headers.Contains("Cache-Control"));
    }

    [Fact]
    public async Task Login_WithSeededUser_ReturnsTokensAndMeReturnsUser()
    {
        using var factory = new ApiWebApplicationFactory();
        using var client = factory.CreateHttpsClient();

        var loginResponse = await client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginApiRequest(
                ApiWebApplicationFactory.AuditorEmail,
                ApiWebApplicationFactory.AuditorPassword));

        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);
        Assert.Equal("no-store", loginResponse.Headers.CacheControl?.ToString());

        var loginPayload = await loginResponse.Content.ReadFromJsonAsync<JsonElement>();
        var accessToken = loginPayload.GetProperty("accessToken").GetString();
        Assert.False(string.IsNullOrWhiteSpace(accessToken));
        Assert.False(string.IsNullOrWhiteSpace(loginPayload.GetProperty("refreshToken").GetString()));

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        var meResponse = await client.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.OK, meResponse.StatusCode);
        var payload = await meResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(factory.AuditorUserId, payload.GetProperty("userId").GetGuid());
        Assert.Equal(ApiWebApplicationFactory.AuditorEmail, payload.GetProperty("email").GetString());
        Assert.Contains(
            payload.GetProperty("roles").EnumerateArray().Select(item => item.GetString()),
            role => role == "Auditor");
    }

    [Fact]
    public async Task Login_WithInvalidCredentials_ReturnsGenericUnauthorized()
    {
        using var factory = new ApiWebApplicationFactory();
        using var client = factory.CreateHttpsClient();

        var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginApiRequest("unknown@example.com", "WrongPassword!123"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("invalid_credentials", problem.GetProperty("code").GetString());
    }

    [Fact]
    public async Task PolicyProtectedEndpoint_WithWrongRole_ReturnsForbidden()
    {
        using var factory = new ApiWebApplicationFactory();
        using var client = factory.CreateHttpsClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            ApiWebApplicationFactory.CreateToken(Guid.NewGuid(), "Recruiter"));

        var response = await client.GetAsync($"/api/jobs/{Guid.NewGuid()}/criteria");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Users_WithAdmin_ReturnsOkAndWithRecruiter_ReturnsForbidden()
    {
        using var factory = new ApiWebApplicationFactory();
        using var adminClient = factory.CreateHttpsClient();
        adminClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            ApiWebApplicationFactory.CreateToken(factory.AdminUserId, "Admin"));

        var adminResponse = await adminClient.GetAsync("/api/users");

        Assert.Equal(HttpStatusCode.OK, adminResponse.StatusCode);

        using var recruiterClient = factory.CreateHttpsClient();
        recruiterClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            ApiWebApplicationFactory.CreateToken(Guid.NewGuid(), "Recruiter"));

        var recruiterResponse = await recruiterClient.GetAsync("/api/users");

        Assert.Equal(HttpStatusCode.Forbidden, recruiterResponse.StatusCode);
    }

    [Fact]
    public async Task Login_IsRateLimited()
    {
        using var factory = new ApiWebApplicationFactory();
        using var client = factory.CreateHttpsClient();

        HttpStatusCode statusCode = default;
        for (var attempt = 0; attempt < 6; attempt++)
        {
            var response = await client.PostAsJsonAsync(
                "/api/auth/login",
                new LoginApiRequest("unknown@example.com", "WrongPassword!123"));
            statusCode = response.StatusCode;
        }

        Assert.Equal(HttpStatusCode.TooManyRequests, statusCode);
    }

    [Fact]
    public async Task Health_ReturnsSecurityHeaders()
    {
        using var factory = new ApiWebApplicationFactory();
        using var client = factory.CreateHttpsClient();

        var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("DENY", response.Headers.GetValues("X-Frame-Options").Single());
        Assert.Equal("no-referrer", response.Headers.GetValues("Referrer-Policy").Single());
    }
}
