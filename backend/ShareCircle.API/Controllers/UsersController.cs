using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.JsonWebTokens;
using ShareCircle.Domain.Constants;
using ShareCircle.Infrastructure.Services;

namespace ShareCircle.API.Controllers;

[ApiController]
[Authorize]
[Route("api/users")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class UsersController : ControllerBase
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

    [Authorize(Roles = Roles.Admin)]
    [HttpGet("admin/check")]
    public IActionResult CheckAdmin()
    {
        return Ok(new { IsAdmin = true });
    }
}
