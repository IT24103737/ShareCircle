using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.JsonWebTokens;
using ShareCircle.Application.DTOs.Profiles;
using ShareCircle.Application.Interfaces;
using ShareCircle.Domain.Constants;

namespace ShareCircle.API.Controllers;

[ApiController, Authorize(Roles = Roles.Admin), Route("api/moderation")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class ModerationController(IModerationService moderation) : ControllerBase
{
    [HttpGet("members")]
    public async Task<IActionResult> Members([FromQuery] int page = 1, CancellationToken cancellationToken = default) =>
        Ok(await moderation.MembersAsync(Math.Clamp(page, 1, 10000), cancellationToken));
    [HttpGet("listings")]
    public async Task<IActionResult> Listings([FromQuery] int page = 1, CancellationToken cancellationToken = default) =>
        Ok(await moderation.ListingsAsync(Math.Clamp(page, 1, 10000), cancellationToken));
    [HttpGet("community-requests")]
    public async Task<IActionResult> CommunityRequests([FromQuery] int page = 1, CancellationToken cancellationToken = default) =>
        Ok(await moderation.CommunityRequestsAsync(Math.Clamp(page, 1, 10000), cancellationToken));
    [HttpPut("members/{id:guid}")]
    public async Task<IActionResult> Member(Guid id, ModerationRequest request, CancellationToken cancellationToken) =>
        Result(await moderation.SetMemberAsync(ActorId, id, request, cancellationToken));
    [HttpPut("listings/{id:guid}")]
    public async Task<IActionResult> Listing(Guid id, ModerationRequest request, CancellationToken cancellationToken) =>
        Result(await moderation.SetListingAsync(ActorId, id, request, cancellationToken));
    [HttpPut("community-requests/{id:guid}")]
    public async Task<IActionResult> CommunityRequest(Guid id, ModerationRequest request, CancellationToken cancellationToken) =>
        Result(await moderation.SetCommunityRequestAsync(ActorId, id, request, cancellationToken));
    private Guid ActorId => Guid.Parse(User.FindFirstValue(JwtRegisteredClaimNames.Sub)!);
    private IActionResult Result(ModerationStatus status) => status switch
    {
        ModerationStatus.Saved => NoContent(),
        ModerationStatus.NotFound => NotFound(),
        ModerationStatus.Protected => Conflict(new { Message = "Administrator accounts are protected from suspension." }),
        _ => Conflict(new { Message = "The listing changed. Reload and try again." })
    };
}
