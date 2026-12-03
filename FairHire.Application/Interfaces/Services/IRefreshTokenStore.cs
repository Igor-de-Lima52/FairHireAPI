using FairHire.Application.DTOs.Authentication;

namespace FairHire.Application.Interfaces.Services;

public interface IRefreshTokenStore
{
    Task<IssuedRefreshToken> CreateAsync(
        Guid userId,
        DateTime nowUtc,
        TimeSpan lifetime,
        CancellationToken cancellationToken = default);

    Task<RefreshTokenRotationResult> RotateAsync(
        string rawToken,
        DateTime nowUtc,
        TimeSpan lifetime,
        CancellationToken cancellationToken = default);

    Task RevokeAsync(
        string rawToken,
        DateTime nowUtc,
        string reason,
        CancellationToken cancellationToken = default);

    Task RevokeAllForUserAsync(
        Guid userId,
        DateTime nowUtc,
        string reason,
        CancellationToken cancellationToken = default);
}
