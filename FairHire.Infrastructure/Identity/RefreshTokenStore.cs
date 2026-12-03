using System.Security.Cryptography;
using System.Text;
using FairHire.Application.DTOs.Authentication;
using FairHire.Application.Interfaces.Services;
using FairHire.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace FairHire.Infrastructure.Identity;

public sealed class RefreshTokenStore : IRefreshTokenStore
{
    private readonly FairHireDbContext _context;

    public RefreshTokenStore(FairHireDbContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        _context = context;
    }

    public async Task<IssuedRefreshToken> CreateAsync(
        Guid userId,
        DateTime nowUtc,
        TimeSpan lifetime,
        CancellationToken cancellationToken = default)
    {
        EnsureValidLifetime(lifetime);

        var rawToken = GenerateToken();
        var token = RefreshToken.Create(
            userId,
            HashToken(rawToken),
            Guid.NewGuid(),
            nowUtc,
            nowUtc.Add(lifetime));

        _context.RefreshTokens.Add(token);
        await _context.SaveChangesAsync(cancellationToken);

        return new IssuedRefreshToken(rawToken, token.ExpiresAtUtc);
    }

    public async Task<RefreshTokenRotationResult> RotateAsync(
        string rawToken,
        DateTime nowUtc,
        TimeSpan lifetime,
        CancellationToken cancellationToken = default)
    {
        EnsureValidLifetime(lifetime);

        var tokenHash = HashToken(rawToken);
        var currentToken = await _context.RefreshTokens
            .SingleOrDefaultAsync(token => token.TokenHash == tokenHash, cancellationToken);

        if (currentToken is null)
        {
            return new RefreshTokenRotationResult(RefreshTokenRotationStatus.Invalid, null, null);
        }

        if (currentToken.RevokedAtUtc is not null)
        {
            await RevokeAllForUserAsync(
                currentToken.UserId,
                nowUtc,
                "RefreshTokenReuseDetected",
                cancellationToken);

            return new RefreshTokenRotationResult(
                RefreshTokenRotationStatus.Reused,
                currentToken.UserId,
                null);
        }

        if (currentToken.ExpiresAtUtc <= nowUtc)
        {
            currentToken.Revoke(nowUtc, "Expired");
            await _context.SaveChangesAsync(cancellationToken);

            return new RefreshTokenRotationResult(
                RefreshTokenRotationStatus.Expired,
                currentToken.UserId,
                null);
        }

        var replacementRawToken = GenerateToken();
        var replacementToken = RefreshToken.Create(
            currentToken.UserId,
            HashToken(replacementRawToken),
            currentToken.FamilyId,
            nowUtc,
            nowUtc.Add(lifetime));

        currentToken.Revoke(nowUtc, "Rotated");
        currentToken.MarkReplacedBy(replacementToken.Id);

        _context.RefreshTokens.Add(replacementToken);
        await _context.SaveChangesAsync(cancellationToken);

        return new RefreshTokenRotationResult(
            RefreshTokenRotationStatus.Success,
            currentToken.UserId,
            new IssuedRefreshToken(replacementRawToken, replacementToken.ExpiresAtUtc));
    }

    public async Task RevokeAsync(
        string rawToken,
        DateTime nowUtc,
        string reason,
        CancellationToken cancellationToken = default)
    {
        var tokenHash = HashToken(rawToken);
        var token = await _context.RefreshTokens
            .SingleOrDefaultAsync(current => current.TokenHash == tokenHash, cancellationToken);

        if (token is null || token.RevokedAtUtc is not null)
        {
            return;
        }

        token.Revoke(nowUtc, reason);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task RevokeAllForUserAsync(
        Guid userId,
        DateTime nowUtc,
        string reason,
        CancellationToken cancellationToken = default)
    {
        var tokens = await _context.RefreshTokens
            .Where(token => token.UserId == userId && token.RevokedAtUtc == null)
            .ToListAsync(cancellationToken);

        if (tokens.Count == 0)
        {
            return;
        }

        foreach (var token in tokens)
        {
            token.Revoke(nowUtc, reason);
        }

        await _context.SaveChangesAsync(cancellationToken);
    }

    private static string GenerateToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(64);

        return Convert.ToBase64String(bytes)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }

    private static string HashToken(string rawToken)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(rawToken));
        return Convert.ToHexString(hash);
    }

    private static void EnsureValidLifetime(TimeSpan lifetime)
    {
        if (lifetime <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(lifetime), "Refresh token lifetime must be positive.");
        }
    }
}
