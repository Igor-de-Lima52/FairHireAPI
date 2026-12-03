using System.Text.Json;
using FairHire.API.Middleware;
using FairHire.Application.Common.Exceptions;
using FairHire.Domain.Exceptions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Hosting.Internal;
using Microsoft.Extensions.Logging.Abstractions;

namespace FairHire.Tests.API;

public sealed class GlobalExceptionMiddlewareTests
{
    [Fact]
    public async Task ValidationException_MapsToBadRequestWithErrors()
    {
        var exception = new ValidationException(
            "Validation failed.",
            new Dictionary<string, string[]> { ["email"] = ["Email is required."] });

        var context = await InvokeAsync(exception, Environments.Production);

        Assert.Equal(StatusCodes.Status400BadRequest, context.Response.StatusCode);
        Assert.Equal("application/problem+json", context.Response.ContentType);
        using var payload = await ReadProblemAsync(context);
        Assert.Equal("Validation failed", payload.RootElement.GetProperty("title").GetString());
        Assert.Equal(
            "Email is required.",
            payload.RootElement.GetProperty("errors").GetProperty("email")[0].GetString());
        Assert.False(string.IsNullOrWhiteSpace(
            payload.RootElement.GetProperty("traceId").GetString()));
    }

    [Theory]
    [InlineData(typeof(DomainException), StatusCodes.Status400BadRequest, "Domain rule violation")]
    [InlineData(typeof(NotFoundException), StatusCodes.Status404NotFound, "Resource not found")]
    [InlineData(typeof(ConflictException), StatusCodes.Status409Conflict, "Conflict")]
    [InlineData(typeof(UnauthorizedAccessException), StatusCodes.Status403Forbidden, "Forbidden")]
    public async Task KnownExceptions_MapToExpectedProblemDetails(
        Type exceptionType,
        int expectedStatus,
        string expectedTitle)
    {
        var exception = (Exception)Activator.CreateInstance(exceptionType, "Failure")!;

        var context = await InvokeAsync(exception, Environments.Production);

        Assert.Equal(expectedStatus, context.Response.StatusCode);
        using var payload = await ReadProblemAsync(context);
        Assert.Equal(expectedTitle, payload.RootElement.GetProperty("title").GetString());
        Assert.Equal("Failure", payload.RootElement.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task UnhandledException_InProduction_MasksSensitiveDetail()
    {
        var context = await InvokeAsync(
            new InvalidOperationException("SQL connection string contains password"),
            Environments.Production);

        Assert.Equal(StatusCodes.Status500InternalServerError, context.Response.StatusCode);
        using var payload = await ReadProblemAsync(context);
        Assert.Equal("Unexpected error", payload.RootElement.GetProperty("title").GetString());
        Assert.Equal(
            "An unexpected error occurred while processing the request.",
            payload.RootElement.GetProperty("detail").GetString());
        Assert.DoesNotContain(
            "password",
            payload.RootElement.GetRawText(),
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task UnhandledException_InDevelopment_KeepsExceptionDetail()
    {
        var context = await InvokeAsync(
            new InvalidOperationException("Detailed development failure"),
            Environments.Development);

        Assert.Equal(StatusCodes.Status500InternalServerError, context.Response.StatusCode);
        using var payload = await ReadProblemAsync(context);
        Assert.Equal(
            "Detailed development failure",
            payload.RootElement.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task AbortedRequest_DoesNotWriteAnErrorResponse()
    {
        var context = new DefaultHttpContext
        {
            RequestAborted = new CancellationToken(canceled: true)
        };
        context.Response.Body = new MemoryStream();
        var middleware = new GlobalExceptionMiddleware(
            _ => throw new OperationCanceledException(),
            NullLogger<GlobalExceptionMiddleware>.Instance,
            new HostingEnvironment { EnvironmentName = Environments.Production });

        await middleware.InvokeAsync(context);

        Assert.Equal(StatusCodes.Status200OK, context.Response.StatusCode);
        Assert.Equal(0, context.Response.Body.Length);
    }

    private static async Task<DefaultHttpContext> InvokeAsync(Exception exception, string environmentName)
    {
        var context = new DefaultHttpContext();
        context.Request.Method = "GET";
        context.Request.Path = "/api/test";
        context.Response.Body = new MemoryStream();
        var middleware = new GlobalExceptionMiddleware(
            _ => throw exception,
            NullLogger<GlobalExceptionMiddleware>.Instance,
            new HostingEnvironment { EnvironmentName = environmentName });

        await middleware.InvokeAsync(context);
        context.Response.Body.Position = 0;

        return context;
    }

    private static async Task<JsonDocument> ReadProblemAsync(HttpContext context)
    {
        return await JsonDocument.ParseAsync(context.Response.Body);
    }
}

public sealed class SecurityHeadersMiddlewareTests
{
    [Fact]
    public async Task Invoke_AddsSecurityHeadersToEveryResponse()
    {
        var context = CreateContext("/health");

        await InvokeAsync(context);

        Assert.Equal("nosniff", context.Response.Headers["X-Content-Type-Options"]);
        Assert.Equal("DENY", context.Response.Headers["X-Frame-Options"]);
        Assert.Equal("no-referrer", context.Response.Headers["Referrer-Policy"]);
        Assert.Equal(
            "camera=(), microphone=(), geolocation=()",
            context.Response.Headers["Permissions-Policy"]);
        Assert.False(context.Response.Headers.ContainsKey("Cache-Control"));
    }

    [Theory]
    [InlineData("/api/auth/login")]
    [InlineData("/api/auth/me")]
    [InlineData("/api/users")]
    [InlineData("/api/users/00000000-0000-0000-0000-000000000001")]
    public async Task Invoke_PreventsCachingForAuthAndUserRoutes(string path)
    {
        var context = CreateContext(path);

        await InvokeAsync(context);

        Assert.Equal("no-store", context.Response.Headers["Cache-Control"]);
        Assert.Equal("no-cache", context.Response.Headers["Pragma"]);
    }

    [Theory]
    [InlineData("/api/authentication")]
    [InlineData("/api/pipeline")]
    [InlineData("/api/blind-profiles")]
    public async Task Invoke_DoesNotPreventCachingForUnrelatedRoutes(string path)
    {
        var context = CreateContext(path);

        await InvokeAsync(context);

        Assert.False(context.Response.Headers.ContainsKey("Cache-Control"));
        Assert.False(context.Response.Headers.ContainsKey("Pragma"));
    }

    [Fact]
    public async Task Invoke_DoesNotOverwriteExistingSecurityHeaders()
    {
        var context = CreateContext("/health");
        context.Response.Headers["X-Frame-Options"] = "SAMEORIGIN";

        await InvokeAsync(context);

        Assert.Equal("SAMEORIGIN", context.Response.Headers["X-Frame-Options"]);
    }

    private static async Task InvokeAsync(DefaultHttpContext context)
    {
        await CreateMiddleware().InvokeAsync(context);

        var feature = (CapturingResponseFeature)context.Features.Get<IHttpResponseFeature>()!;
        await feature.FireOnStartingAsync();
    }

    private static SecurityHeadersMiddleware CreateMiddleware()
    {
        return new SecurityHeadersMiddleware(context =>
        {
            context.Response.StatusCode = StatusCodes.Status200OK;

            return Task.CompletedTask;
        });
    }

    private static DefaultHttpContext CreateContext(string path)
    {
        var seed = new DefaultHttpContext();
        seed.Features.Set<IHttpResponseFeature>(new CapturingResponseFeature());

        var context = new DefaultHttpContext(seed.Features);
        context.Request.Path = path;
        context.Response.Body = new MemoryStream();

        return context;
    }

    private sealed class CapturingResponseFeature : IHttpResponseFeature
    {
        private readonly List<(Func<object, Task> Callback, object State)> _onStarting = [];

        public int StatusCode { get; set; } = StatusCodes.Status200OK;

        public string? ReasonPhrase { get; set; }

        public IHeaderDictionary Headers { get; set; } = new HeaderDictionary();

        public Stream Body { get; set; } = Stream.Null;

        public bool HasStarted { get; private set; }

        public void OnStarting(Func<object, Task> callback, object state) =>
            _onStarting.Add((callback, state));

        public void OnCompleted(Func<object, Task> callback, object state)
        {
        }

        public async Task FireOnStartingAsync()
        {
            for (var index = _onStarting.Count - 1; index >= 0; index--)
            {
                await _onStarting[index].Callback(_onStarting[index].State);
            }

            _onStarting.Clear();
            HasStarted = true;
        }
    }
}
