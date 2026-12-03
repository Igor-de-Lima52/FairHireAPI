namespace FairHire.Infrastructure.Identity;

public sealed class RefreshToken
{
    private RefreshToken()
    {
        TokenHash = null!;
    }

    private RefreshToken(
        Guid userId,
        string tokenHash,
        Guid familyId,
        DateTime createdAtUtc,
        DateTime expiresAtUtc)
    {
        Id = Guid.NewGuid();
        UserId = userId;
        TokenHash = tokenHash;
        FamilyId = familyId;
        CreatedAtUtc = createdAtUtc;
        ExpiresAtUtc = expiresAtUtc;
    }

    public Guid Id { get; private set; }

    public Guid UserId { get; private set; }

    public string TokenHash { get; private set; }

    public Guid FamilyId { get; private set; }

    public DateTime CreatedAtUtc { get; private set; }

    public DateTime ExpiresAtUtc { get; private set; }

    public DateTime? RevokedAtUtc { get; private set; }

    public string? RevokedReason { get; private set; }

    public Guid? ReplacedByTokenId { get; private set; }

    public ApplicationUser User { get; private set; } = null!;

    public bool IsActive(DateTime nowUtc)
    {
        return RevokedAtUtc is null && ExpiresAtUtc > nowUtc;
    }

    public void Revoke(DateTime timestampUtc, string reason)
    {
        RevokedAtUtc ??= timestampUtc;
        RevokedReason ??= reason;
    }

    public void MarkReplacedBy(Guid replacementTokenId)
    {
        ReplacedByTokenId = replacementTokenId;
    }

    public static RefreshToken Create(
        Guid userId,
        string tokenHash,
        Guid familyId,
        DateTime createdAtUtc,
        DateTime expiresAtUtc)
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException("Refresh token must reference a user.", nameof(userId));
        }

        if (string.IsNullOrWhiteSpace(tokenHash))
        {
            throw new ArgumentException("Refresh token hash is required.", nameof(tokenHash));
        }

        if (expiresAtUtc <= createdAtUtc)
        {
            throw new ArgumentException("Refresh token expiry must be after creation.", nameof(expiresAtUtc));
        }

        return new RefreshToken(userId, tokenHash, familyId, createdAtUtc, expiresAtUtc);
    }
}
