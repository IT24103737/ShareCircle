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

    public AuthController(
        IAuthService authService,
        IOnboardingSessionService onboarding,
        IAccountVerificationService verification)
    {
        _authService = authService;
        _onboarding = onboarding;
        _verification = verification;
    }

    [AllowAnonymous]
    [HttpPost("register")]
    public async Task<IActionResult> Register(
        [FromBody] RegisterRequest request)
    {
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
    public async Task<ActionResult<LoginResponse>> Login([FromBody] LoginRequest request)
    {
        var response = await _authService.LoginAsync(request);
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
