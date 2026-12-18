using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.JsonWebTokens;
using ShareCircle.Application.DTOs.Community;
using ShareCircle.Application.Interfaces;

namespace ShareCircle.API.Controllers;

[ApiController]
[Authorize]
[Route("api/community-requests")]
public sealed class CommunityRequestsController(ICommunityRequestService requests) : ControllerBase
{
    [AllowAnonymous]
    [HttpGet]
    public async Task<ActionResult<CommunityRequestPage>> Browse([FromQuery] CommunityRequestQuery query,
        CancellationToken cancellationToken) => Ok(await requests.BrowseAsync(query, cancellationToken));

    [HttpGet("mine")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<ActionResult<CommunityRequestPage>> Mine([FromQuery] CommunityRequestQuery query,
        CancellationToken cancellationToken) => Ok(await requests.MineAsync(UserId, query, cancellationToken));

    [HttpPost]
    public async Task<ActionResult<CommunityRequestResponse>> Create([FromBody] CommunityRequestInput input,
        CancellationToken cancellationToken)
    {
        var result = await requests.CreateAsync(UserId, input, cancellationToken);
        return result.Request is { } created ? StatusCode(StatusCodes.Status201Created, created) : Failure(result.Status);
    }

    [HttpPost("{id:guid}/close")]
    public Task<ActionResult<CommunityRequestResponse>> Close(Guid id, CancellationToken cancellationToken) =>
        SetClosed(id, true, cancellationToken);

    [HttpPost("{id:guid}/reopen")]
    public Task<ActionResult<CommunityRequestResponse>> Reopen(Guid id, CancellationToken cancellationToken) =>
        SetClosed(id, false, cancellationToken);

    [HttpPost("{id:guid}/offers")]
    public async Task<ActionResult<object>> Offer(Guid id, [FromBody] CommunityOfferInput input,
        CancellationToken cancellationToken)
    {
        var result = await requests.OfferAsync(UserId, id, input, cancellationToken);
        return result.ThreadId is Guid threadId ? Ok(new { ThreadId = threadId }) : Failure(result.Status);
    }

    [HttpGet("offers/mine")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<ActionResult<IReadOnlyList<CommunityOfferResponse>>> MyOffers(CancellationToken cancellationToken) =>
        Ok(await requests.MyOffersAsync(UserId, cancellationToken));

    [HttpPost("offers/{id:guid}/withdraw")]
    public async Task<IActionResult> WithdrawOffer(Guid id, CancellationToken cancellationToken)
    {
        var status = await requests.WithdrawOfferAsync(UserId, id, cancellationToken);
        return status == CommunityRequestWriteStatus.Saved ? NoContent() : Failure(status);
    }

    private async Task<ActionResult<CommunityRequestResponse>> SetClosed(Guid id, bool closed,
        CancellationToken cancellationToken)
    {
        var result = await requests.SetClosedAsync(UserId, id, closed, cancellationToken);
        return result.Request is { } updated ? Ok(updated) : Failure(result.Status);
    }

    private ActionResult Failure(CommunityRequestWriteStatus status) => status switch
    {
        CommunityRequestWriteStatus.Invalid => BadRequest(new { Message = "Choose an active category and provide a title, description, and city." }),
        CommunityRequestWriteStatus.Conflict => Conflict(new { Message = "This request or offer changed, or the item is already offered. Reload and try again." }),
        _ => NotFound()
    };

    private Guid UserId => Guid.Parse(User.FindFirstValue(JwtRegisteredClaimNames.Sub)!);
}
