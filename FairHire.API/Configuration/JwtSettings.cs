namespace FairHire.API.Configuration;

public sealed class JwtSettings
{
    public const string SectionName = "Jwt";

    public string Issuer { get; init; } = "FairHire";
    public string Audience { get; init; } = "FairHire.Client";
    public string SecretKey { get; init; } = string.Empty;
    public int ExpirationMinutes { get; init; } = 15;

    public void EnsureValid()
    {
        if (string.IsNullOrWhiteSpace(Issuer))
            throw new InvalidOperationException("Jwt:Issuer is required.");

        if (string.IsNullOrWhiteSpace(Audience))
            throw new InvalidOperationException("Jwt:Audience is required.");

        if (ExpirationMinutes <= 0)
            throw new InvalidOperationException("Jwt:ExpirationMinutes must be greater than zero.");
    }
}
