using ShareCircle.Application.DTOs.Auth;

namespace ShareCircle.Application.Interfaces;

public interface IJwtTokenService
{
    AccessTokenResult CreateAccessToken(
        Guid userId,
        string email,
        IEnumerable<string> roles);
}
