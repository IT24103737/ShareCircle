using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using ShareCircle.Application.DTOs.Auth;
using ShareCircle.Application.Interfaces;
using ShareCircle.Application.Settings;

namespace ShareCircle.Infrastructure.Services;

public sealed class JwtTokenService : IJwtTokenService
{
    public const string RoleClaimType = "role";
    public const string SessionClaimType = "sid";

    private readonly JsonWebTokenHandler _tokenHandler = new();
    private readonly JwtSettings _settings;
    private readonly SigningCredentials _signingCredentials;

    public JwtTokenService(IOptions<JwtSettings> settings)
    {
        _settings = settings.Value;
        _signingCredentials = new SigningCredentials(
            new SymmetricSecurityKey(Convert.FromBase64String(_settings.SecretKey)),
            SecurityAlgorithms.HmacSha256);
    }

    public AccessTokenResult CreateAccessToken(
        Guid userId,
        Guid sessionId,
        DateTimeOffset sessionExpiresAt,
        string email,
        IEnumerable<string> roles)
    {
        var issuedAt = DateTimeOffset.FromUnixTimeSeconds(DateTimeOffset.UtcNow.ToUnixTimeSeconds());
        var expiresAt = issuedAt.AddMinutes(_settings.AccessTokenExpirationMinutes);
        var sessionExpiration = DateTimeOffset.FromUnixTimeSeconds(sessionExpiresAt.ToUnixTimeSeconds());
        if (expiresAt > sessionExpiration)
        {
            expiresAt = sessionExpiration;
        }

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = _settings.Issuer,
            Audience = _settings.Audience,
            IssuedAt = issuedAt.UtcDateTime,
            NotBefore = issuedAt.UtcDateTime,
            Expires = expiresAt.UtcDateTime,
            SigningCredentials = _signingCredentials,
            Claims = new Dictionary<string, object>
            {
                [JwtRegisteredClaimNames.Sub] = userId.ToString(),
                [JwtRegisteredClaimNames.Email] = email,
                [JwtRegisteredClaimNames.Jti] = Guid.NewGuid().ToString(),
                [SessionClaimType] = sessionId.ToString(),
                [RoleClaimType] = roles.ToArray()
            }
        };

        return new AccessTokenResult(_tokenHandler.CreateToken(descriptor), expiresAt);
    }
}
