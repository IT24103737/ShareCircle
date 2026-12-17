using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.JsonWebTokens;
using ShareCircle.Application.DTOs.Profiles;
using ShareCircle.Application.Interfaces;
using ShareCircle.Domain.Constants;

namespace ShareCircle.API.Controllers;

[ApiController]
[Authorize]
[Route("api/dashboard")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class DashboardController(IMemberDashboardService dashboard, IAdminDashboardService adminDashboard) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<MemberDashboardResponse>> Get(CancellationToken cancellationToken) =>
        Ok(await dashboard.GetAsync(Guid.Parse(User.FindFirstValue(JwtRegisteredClaimNames.Sub)!), cancellationToken));

    [Authorize(Roles = Roles.Admin)]
    [HttpGet("admin")]
    public async Task<ActionResult<AdminDashboardResponse>> GetAdmin(CancellationToken cancellationToken) =>
        Ok(await adminDashboard.GetAsync(cancellationToken));

    [Authorize(Roles = Roles.Admin)]
    [HttpGet("admin/{category}")]
    public async Task<ActionResult<AdminStatisticPage>> Detail(string category, [FromQuery] int page,
        CancellationToken cancellationToken)
    {
        var result = await adminDashboard.DetailAsync(category, Math.Clamp(page, 1, 10000), cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }
}
