using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.JsonWebTokens;
using ShareCircle.Domain.Constants;
using ShareCircle.Application.DTOs.Profiles;
using ShareCircle.Application.Interfaces;
using ShareCircle.Infrastructure.Services;

namespace ShareCircle.API.Controllers;

[ApiController]
[Authorize]
[Route("api/users")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class UsersController(IPublicProfileService publicProfiles) : ControllerBase
{
    [HttpGet("me")]
    public IActionResult Me()
    {
        return Ok(new
        {
            UserId = User.FindFirstValue(JwtRegisteredClaimNames.Sub),
            Email = User.FindFirstValue(JwtRegisteredClaimNames.Email),
            FirstName = User.FindFirstValue(JwtRegisteredClaimNames.GivenName),
            LastName = User.FindFirstValue(JwtRegisteredClaimNames.FamilyName),
            Roles = User.FindAll(JwtTokenService.RoleClaimType).Select(claim => claim.Value).ToArray()
        });
    }

    [AllowAnonymous]
    [HttpGet("{id:guid}/profile")]
    public async Task<ActionResult<PublicProfileResponse>> PublicProfile(Guid id, CancellationToken cancellationToken)
    {
        var profile = await publicProfiles.GetAsync(id, cancellationToken);
        return profile is null ? NotFound() : Ok(profile);
    }

    [HttpGet("me/public-profile")]
    public async Task<ActionResult<PublicProfileResponse>> MyPublicProfile(CancellationToken cancellationToken)
    {
        var profile = await publicProfiles.GetAsync(CurrentUserId, cancellationToken);
        return profile is null ? NotFound() : Ok(profile);
    }

    [HttpPut("me/public-profile")]
    public async Task<ActionResult<PublicProfileResponse>> UpdatePublicProfile(
        [FromBody] PublicProfileRequest request, CancellationToken cancellationToken)
    {
        var profile = await publicProfiles.UpdateAsync(CurrentUserId, request, cancellationToken);
        return profile is null ? NotFound() : Ok(profile);
    }

    private Guid CurrentUserId => Guid.Parse(User.FindFirstValue(JwtRegisteredClaimNames.Sub)!);

    [Authorize(Roles = Roles.Admin)]
    [HttpGet("admin/check")]
    public IActionResult CheckAdmin()
    {
        return Ok(new { IsAdmin = true });
    }
}
