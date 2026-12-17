using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.JsonWebTokens;
using ShareCircle.Application.DTOs.Notifications;
using ShareCircle.Application.Interfaces;
using ShareCircle.Domain.Enums;

namespace ShareCircle.API.Controllers;

[ApiController]
[Authorize]
[Route("api/notifications")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class NotificationsController(IMemberNotificationService notifications) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<NotificationSnapshot>> Get(CancellationToken cancellationToken) =>
        Ok(await notifications.GetAsync(UserId, cancellationToken));

    [HttpPost("seen")]
    public async Task<IActionResult> MarkSeen([FromBody] MarkNotificationsSeenRequest request,
        CancellationToken cancellationToken)
    {
        if (request.Ids is null || request.Ids.Count > 50) return BadRequest();
        await notifications.MarkSeenAsync(UserId, request.Ids, cancellationToken);
        return NoContent();
    }

    [HttpPost("read/{category}")]
    public async Task<IActionResult> MarkCategoryRead(NotificationCategory category,
        CancellationToken cancellationToken)
    {
        if (!Enum.IsDefined(category)) return BadRequest();
        await notifications.MarkCategoryReadAsync(UserId, category, cancellationToken);
        return NoContent();
    }

    private Guid UserId => Guid.Parse(User.FindFirstValue(JwtRegisteredClaimNames.Sub)!);
}
