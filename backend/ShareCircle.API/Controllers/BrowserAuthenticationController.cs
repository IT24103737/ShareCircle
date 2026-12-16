using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using ShareCircle.Application.DTOs.Auth;
using ShareCircle.Application.Interfaces;

namespace ShareCircle.API.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/auth/browser")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[EnableRateLimiting("auth")]
public sealed class BrowserAuthenticationController(
    IAuthService authService,
    IRefreshSessionService refreshSessions) : ControllerBase
{
    private const string CookieName = "__Host-ShareCircleRefresh";

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken cancellationToken)
    {
        if (!IsSameOriginBrowserRequest())
        {
            return ForbiddenRequest();
        }

        var login = await authService.LoginAsync(request, cancellationToken);
        if (!login.Succeeded)
        {
            var failure = new { login.Message, login.EmailVerificationRequired, login.PhoneVerificationRequired };
            if (login.EmailVerificationRequired || login.PhoneVerificationRequired)
            {
                return StatusCode(StatusCodes.Status403Forbidden, failure);
            }

            return Unauthorized(failure);
        }

        if (Request.Cookies.TryGetValue(CookieName, out var previousToken))
        {
            await refreshSessions.RevokeAsync(previousToken, cancellationToken);
        }

        SetRefreshCookie(login.RefreshToken!, login.RefreshTokenExpiresAt!.Value);
        return Ok(new { login.AccessToken, login.AccessTokenExpiresAt });
    }

    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh(CancellationToken cancellationToken)
    {
        if (!IsSameOriginBrowserRequest())
        {
            return ForbiddenRequest();
        }

        if (!Request.Cookies.TryGetValue(CookieName, out var refreshToken))
        {
            return Unauthorized();
        }

        var tokens = await refreshSessions.RotateAsync(refreshToken, cancellationToken);
        if (tokens is null)
        {
            Response.Cookies.Delete(CookieName, RefreshCookieOptions());
            return Unauthorized();
        }

        SetRefreshCookie(tokens.RefreshToken, tokens.RefreshTokenExpiresAt);
        return Ok(new { tokens.AccessToken, tokens.AccessTokenExpiresAt });
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        if (!IsSameOriginBrowserRequest())
        {
            return ForbiddenRequest();
        }

        if (Request.Cookies.TryGetValue(CookieName, out var refreshToken))
        {
            await refreshSessions.RevokeAsync(refreshToken, cancellationToken);
        }

        Response.Cookies.Delete(CookieName, RefreshCookieOptions());
        return NoContent();
    }

    private bool IsSameOriginBrowserRequest()
    {
        // HTML forms cannot set this header. Cross-origin scripts require a CORS preflight.
        return Request.Headers["X-ShareCircle-Browser"] == "1" &&
            (!Request.Headers.TryGetValue("Sec-Fetch-Site", out var site) || site == "same-origin");
    }

    private IActionResult ForbiddenRequest() => StatusCode(StatusCodes.Status403Forbidden);

    private void SetRefreshCookie(string token, DateTimeOffset expiresAt)
    {
        var options = RefreshCookieOptions();
        options.Expires = expiresAt;
        Response.Cookies.Append(CookieName, token, options);
    }

    private static CookieOptions RefreshCookieOptions() => new()
    {
        Path = "/",
        HttpOnly = true,
        Secure = true,
        SameSite = SameSiteMode.Strict,
        IsEssential = true
    };
}
