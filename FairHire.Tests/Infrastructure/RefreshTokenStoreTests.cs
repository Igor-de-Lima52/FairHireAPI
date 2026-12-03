using FairHire.Application.DTOs.Authentication;
using FairHire.Infrastructure.Data;
using FairHire.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;

namespace FairHire.Tests.Infrastructure;

public sealed class RefreshTokenStoreTests
{
    [Fact]
    public async Task Create_PersistsOnlyHashAndReturnsRawToken()
    {
        await using var context = CreateContext();
        var store = new RefreshTokenStore(context);
        var userId = Guid.NewGuid();
        var now = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

        var issued = await store.CreateAsync(userId, now, TimeSpan.FromDays(7));

        var persisted = Assert.Single(context.RefreshTokens);
        Assert.False(string.IsNullOrWhiteSpace(issued.Token));
        Assert.NotEqual(issued.Token, persisted.TokenHash);
        Assert.Equal(64, persisted.TokenHash.Length);
        Assert.Equal(userId, persisted.UserId);
        Assert.Equal(now, persisted.CreatedAtUtc);
        Assert.Equal(now.AddDays(7), persisted.ExpiresAtUtc);
        Assert.Null(persisted.RevokedAtUtc);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task Create_WithNonPositiveLifetime_Throws(int lifetimeDays)
    {
        await using var context = CreateContext();
        var store = new RefreshTokenStore(context);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            store.CreateAsync(Guid.NewGuid(), DateTime.UtcNow, TimeSpan.FromDays(lifetimeDays)));
    }

    [Fact]
    public async Task Rotate_WithUnknownToken_ReturnsInvalid()
    {
        await using var context = CreateContext();
        var store = new RefreshTokenStore(context);

        var result = await store.RotateAsync("unknown", DateTime.UtcNow, TimeSpan.FromDays(7));

        Assert.Equal(RefreshTokenRotationStatus.Invalid, result.Status);
        Assert.Null(result.UserId);
        Assert.Null(result.Token);
    }

    [Fact]
    public async Task Rotate_WithActiveToken_RevokesOldTokenAndReturnsReplacementInSameFamily()
    {
        await using var context = CreateContext();
        var store = new RefreshTokenStore(context);
        var userId = Guid.NewGuid();
        var now = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
        var issued = await store.CreateAsync(userId, now, TimeSpan.FromDays(7));
        var original = Assert.Single(context.RefreshTokens);

        var result = await store.RotateAsync(
            issued.Token,
            now.AddMinutes(1),
            TimeSpan.FromDays(7));

        Assert.Equal(RefreshTokenRotationStatus.Success, result.Status);
        Assert.Equal(userId, result.UserId);
        Assert.NotNull(result.Token);
        Assert.NotEqual(issued.Token, result.Token!.Token);
        Assert.Equal("Rotated", original.RevokedReason);
        Assert.NotNull(original.ReplacedByTokenId);
        var replacement = Assert.Single(context.RefreshTokens, token => token.Id == original.ReplacedByTokenId);
        Assert.Equal(original.FamilyId, replacement.FamilyId);
        Assert.Equal(userId, replacement.UserId);
        Assert.NotEqual(result.Token.Token, replacement.TokenHash);
    }

    [Fact]
    public async Task Rotate_WithExpiredToken_RevokesItAndReturnsExpired()
    {
        await using var context = CreateContext();
        var store = new RefreshTokenStore(context);
        var now = new DateTime(2026, 1, 2, 12, 0, 0, DateTimeKind.Utc);
        var issued = await store.CreateAsync(
            Guid.NewGuid(),
            now.AddDays(-2),
            TimeSpan.FromDays(1));
        var token = Assert.Single(context.RefreshTokens);

        var result = await store.RotateAsync(issued.Token, now, TimeSpan.FromDays(7));

        Assert.Equal(RefreshTokenRotationStatus.Expired, result.Status);
        Assert.Equal("Expired", token.RevokedReason);
        Assert.NotNull(token.RevokedAtUtc);
    }

    [Fact]
    public async Task Rotate_WithRevokedToken_ReturnsReusedAndRevokesActiveFamilyTokens()
    {
        await using var context = CreateContext();
        var store = new RefreshTokenStore(context);
        var userId = Guid.NewGuid();
        var now = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
        var issued = await store.CreateAsync(userId, now, TimeSpan.FromDays(7));
        var original = Assert.Single(context.RefreshTokens);
        var rotated = await store.RotateAsync(issued.Token, now.AddMinutes(1), TimeSpan.FromDays(7));
        Assert.NotNull(rotated.Token);
        var replacement = Assert.Single(context.RefreshTokens, token => token.Id == original.ReplacedByTokenId);

        var reuse = await store.RotateAsync(issued.Token, now.AddMinutes(2), TimeSpan.FromDays(7));

        Assert.Equal(RefreshTokenRotationStatus.Reused, reuse.Status);
        Assert.Equal(userId, reuse.UserId);
        Assert.NotNull(replacement.RevokedAtUtc);
        Assert.Equal("RefreshTokenReuseDetected", replacement.RevokedReason);
    }

    [Fact]
    public async Task Revoke_MarksTokenAndPreventsFurtherRotation()
    {
        await using var context = CreateContext();
        var store = new RefreshTokenStore(context);
        var now = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
        var issued = await store.CreateAsync(Guid.NewGuid(), now, TimeSpan.FromDays(7));
        var token = Assert.Single(context.RefreshTokens);

        await store.RevokeAsync(issued.Token, now.AddMinutes(1), "Logout");
        var result = await store.RotateAsync(issued.Token, now.AddMinutes(2), TimeSpan.FromDays(7));

        Assert.Equal("Logout", token.RevokedReason);
        Assert.Equal(RefreshTokenRotationStatus.Reused, result.Status);
    }

    [Fact]
    public async Task RevokeAllForUser_RevokesOnlyThatUsersActiveTokens()
    {
        await using var context = CreateContext();
        var store = new RefreshTokenStore(context);
        var userId = Guid.NewGuid();
        var now = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
        await store.CreateAsync(userId, now, TimeSpan.FromDays(7));
        await store.CreateAsync(userId, now.AddSeconds(1), TimeSpan.FromDays(7));
        await store.CreateAsync(Guid.NewGuid(), now, TimeSpan.FromDays(7));

        await store.RevokeAllForUserAsync(userId, now.AddMinutes(1), "PasswordChanged");

        Assert.Equal(
            2,
            context.RefreshTokens.Count(token =>
                token.UserId == userId &&
                token.RevokedReason == "PasswordChanged"));
        Assert.Equal(
            1,
            context.RefreshTokens.Count(token =>
                token.UserId != userId &&
                token.RevokedAtUtc == null));
    }

    private static FairHireDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<FairHireDbContext>()
            .UseInMemoryDatabase($"RefreshTokenTests-{Guid.NewGuid()}")
            .Options;

        return new FairHireDbContext(options);
    }
}
