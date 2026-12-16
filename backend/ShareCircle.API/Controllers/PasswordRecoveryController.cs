using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using ShareCircle.Application.DTOs.Auth;
using ShareCircle.Application.Interfaces;

namespace ShareCircle.API.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/auth/password")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[EnableRateLimiting("auth")]
public sealed class PasswordRecoveryController(IPasswordRecoveryService recovery) : ControllerBase
{
    [HttpPost("forgot")]
    public IActionResult Forgot([FromBody] PasswordRecoveryRequest request)
    {
        if (!recovery.TryRequestReset(request.Email))
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable,
                new { Message = "Password recovery is temporarily unavailable. Please try again." });
        }

        return Accepted(new { Message = "If the account can be recovered, a password reset code will be sent." });
    }

    [HttpPost("reset")]
    public async Task<IActionResult> Reset([FromBody] PasswordResetRequest request, CancellationToken cancellationToken)
    {
        var result = await recovery.ResetAsync(request, cancellationToken);
        return result.Succeeded ? NoContent() : BadRequest(result);
    }
}
