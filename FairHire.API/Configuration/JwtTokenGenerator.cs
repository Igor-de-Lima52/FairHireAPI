using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using FairHire.Application.DTOs.Authentication;
using FairHire.Application.Interfaces.Services;
using Microsoft.IdentityModel.Tokens;

namespace FairHire.API.Configuration;

public sealed class JwtTokenGenerator : IAccessTokenIssuer
{
    private readonly JwtSettings _settings;

    public JwtTokenGenerator(JwtSettings settings)
    {
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
    }

    public AccessTokenResult Issue(Guid userId, IEnumerable<string> roles)
    {
        ArgumentNullException.ThrowIfNull(roles);

        if (userId == Guid.Empty)
        {
            throw new ArgumentException("A user identifier is required.", nameof(userId));
        }

        _settings.EnsureValid();

        if (string.IsNullOrWhiteSpace(_settings.SecretKey) || Encoding.UTF8.GetByteCount(_settings.SecretKey) < 32)
            throw new InvalidOperationException("Jwt:SecretKey must be at least 32 bytes.");

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, userId.ToString()),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        claims.AddRange(roles.Select(role => new Claim("role", role)));

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_settings.SecretKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var now = DateTime.UtcNow;
        var expiresAtUtc = now.AddMinutes(_settings.ExpirationMinutes);

        var token = new JwtSecurityToken(
            issuer: _settings.Issuer,
            audience: _settings.Audience,
            claims: claims,
            notBefore: now,
            expires: expiresAtUtc,
            signingCredentials: credentials);

        return new AccessTokenResult(
            new JwtSecurityTokenHandler().WriteToken(token),
            expiresAtUtc);
    }
}
