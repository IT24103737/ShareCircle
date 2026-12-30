using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using ShareCircle.Application.DTOs.Auth;
using ShareCircle.Application.DTOs.Verification;
using ShareCircle.Application.Interfaces;
using ShareCircle.Domain.Enums;

namespace ShareCircle.API.Controllers;

[ApiController]
[Route("api/auth")]
[ResponseCache(
    NoStore = true,
    Location = ResponseCacheLocation.None)]
[EnableRateLimiting("auth")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly IOnboardingSessionService _onboarding;
    private readonly IAccountVerificationService _verification;
    private readonly IRefreshSessionService _refreshSessions;
    private readonly IHostEnvironment _environment;

    public AuthController(
        IAuthService authService,
        IOnboardingSessionService onboarding,
        IAccountVerificationService verification,
        IRefreshSessionService refreshSessions,
        IHostEnvironment environment)
    {
        _authService = authService;
        _onboarding = onboarding;
        _verification = verification;
        _refreshSessions = refreshSessions;
        _environment = environment;
    }

    [AllowAnonymous]
    [HttpPost("register")]
    public async Task<IActionResult> Register(
        [FromBody] RegisterRequest request)
    {
        if (_environment.IsProduction())
            return StatusCode(StatusCodes.Status403Forbidden,
                new { Message = "Registration is closed for this private demo." });

        var response =
            await _authService.RegisterAsync(request);

        if (!response.Succeeded)
        {
            return BadRequest(response);
        }

        return StatusCode(
            StatusCodes.Status201Created,
            response);
    }

    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<ActionResult<LoginResponse>> Login(
        [FromBody] LoginRequest request,
        CancellationToken cancellationToken)
    {
        var response = await _authService.LoginAsync(request, cancellationToken);
        if (response.Succeeded)
        {
            return Ok(response);
        }

        if (response.EmailVerificationRequired || response.PhoneVerificationRequired)
        {
            return StatusCode(StatusCodes.Status403Forbidden, response);
        }

        return Unauthorized(response);
    }

    [AllowAnonymous]
    [HttpPost("refresh")]
    public async Task<ActionResult<SessionTokenResult>> Refresh(
        [FromBody] RefreshTokenRequest request,
        CancellationToken cancellationToken)
    {
        var tokens = await _refreshSessions.RotateAsync(request.RefreshToken, cancellationToken);
        if (tokens is null)
        {
            return Unauthorized(new { Message = "Invalid or expired refresh token." });
        }

        return Ok(tokens);
    }

    [AllowAnonymous]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout(
        [FromBody] RefreshTokenRequest request,
        CancellationToken cancellationToken)
    {
        await _refreshSessions.RevokeAsync(request.RefreshToken, cancellationToken);
        return NoContent();
    }

    [AllowAnonymous]
    [HttpPost("onboarding/resume")]
    public async Task<IActionResult> ResumeOnboarding(
        [FromBody] LoginRequest request,
        CancellationToken cancellationToken)
    {
        var response =
            await _authService.ResumeOnboardingAsync(
                request,
                cancellationToken);

        return response.Succeeded
            ? Ok(response)
            : Unauthorized(response);
    }

    [AllowAnonymous]
    [HttpPost("verification/email/send")]
    public Task<IActionResult> SendEmailOtp(
        CancellationToken cancellationToken)
    {
        return SendOtpAsync(
            VerificationPurpose.EmailVerification,
            cancellationToken);
    }

    [AllowAnonymous]
    [HttpPost("verification/email/verify")]
    public Task<IActionResult> VerifyEmailOtp(
        [FromBody] VerifyOtpRequest request,
        CancellationToken cancellationToken)
    {
        return VerifyOtpAsync(
            VerificationPurpose.EmailVerification,
            request,
            cancellationToken);
    }

    [AllowAnonymous]
    [HttpPost("verification/phone/send")]
    public Task<IActionResult> SendPhoneOtp(
        CancellationToken cancellationToken)
    {
        return SendOtpAsync(
            VerificationPurpose.PhoneVerification,
            cancellationToken);
    }

    [AllowAnonymous]
    [HttpPost("verification/phone/verify")]
    public Task<IActionResult> VerifyPhoneOtp(
        [FromBody] VerifyOtpRequest request,
        CancellationToken cancellationToken)
    {
        return VerifyOtpAsync(
            VerificationPurpose.PhoneVerification,
            request,
            cancellationToken);
    }

    private async Task<IActionResult> SendOtpAsync(
        VerificationPurpose purpose,
        CancellationToken cancellationToken)
    {
        var token = GetOnboardingToken();

        var userId = await _onboarding.ValidateAsync(
            token,
            cancellationToken);

        if (userId is null)
        {
            return InvalidSession();
        }

        var response = await _verification.SendAsync(
            userId.Value,
            purpose,
            cancellationToken);

        if (response.RetryAfterSeconds is int retryAfter)
        {
            Response.Headers["Retry-After"] =
                retryAfter.ToString();

            return StatusCode(
                StatusCodes.Status429TooManyRequests,
                response);
        }

        return response.Succeeded
            ? Ok(response)
            : BadRequest(response);
    }

    private async Task<IActionResult> VerifyOtpAsync(
        VerificationPurpose purpose,
        VerifyOtpRequest request,
        CancellationToken cancellationToken)
    {
        var token = GetOnboardingToken();

        var userId = await _onboarding.ValidateAsync(
            token,
            cancellationToken);

        if (userId is null)
        {
            return InvalidSession();
        }

        var response = await _verification.VerifyAsync(
            userId.Value,
            purpose,
            request,
            cancellationToken);

        if (!response.Succeeded)
        {
            return BadRequest(response);
        }

        if (response.AccountVerified)
        {
            await _onboarding.RevokeAsync(
                token,
                cancellationToken);
        }

        return Ok(response);
    }

    private string GetOnboardingToken()
    {
        return Request.Headers["X-Onboarding-Token"]
            .ToString();
    }

    private IActionResult InvalidSession()
    {
        return Unauthorized(new
        {
            Succeeded = false,
            Message = "Invalid or expired onboarding session."
        });
    }
}
