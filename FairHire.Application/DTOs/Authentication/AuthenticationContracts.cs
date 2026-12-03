namespace FairHire.Application.DTOs.Authentication;

public sealed class AuthenticationOptions
{
    public const string SectionName = "Authentication";

    public int RefreshTokenLifetimeDays { get; init; } = 7;

    public void EnsureValid()
    {
        if (RefreshTokenLifetimeDays is < 1 or > 90)
        {
            throw new InvalidOperationException(
                "Authentication:RefreshTokenLifetimeDays must be between 1 and 90.");
        }
    }
}

public sealed record AccessTokenResult(string Token, DateTime ExpiresAtUtc);

public sealed record IssuedRefreshToken(string Token, DateTime ExpiresAtUtc);

public enum RefreshTokenRotationStatus
{
    Success,
    Invalid,
    Expired,
    Reused
}

public sealed record RefreshTokenRotationResult(
    RefreshTokenRotationStatus Status,
    Guid? UserId,
    IssuedRefreshToken? Token);
