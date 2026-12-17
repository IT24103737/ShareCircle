using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.JsonWebTokens;
using ShareCircle.Application.DTOs.Items;
using ShareCircle.Application.DTOs.Messages;
using ShareCircle.Application.Interfaces;

namespace ShareCircle.API.Controllers;

[ApiController]
[Authorize]
[Route("api/messages")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class MessagesController(IMessageService messages) : ControllerBase
{
    [HttpPost("threads")]
    public async Task<ActionResult<MessageThreadSummary>> Start([FromBody] StartMessageThreadRequest request,
        CancellationToken cancellationToken)
    {
        var result = await messages.StartThreadAsync(UserId, request.ListingId, cancellationToken);
        return result.Thread is { } thread ? Ok(thread) : Failure(result.Status);
    }

    [HttpGet("threads")]
    public async Task<ActionResult<MessageThreadPage>> Threads([FromQuery] ListingPageQuery query,
        CancellationToken cancellationToken) => Ok(await messages.GetThreadsAsync(UserId, query, cancellationToken));

    [HttpGet("threads/{id:guid}")]
    public async Task<ActionResult<DirectMessagePage>> Thread(Guid id, [FromQuery] ListingPageQuery query,
        CancellationToken cancellationToken)
    {
        var page = await messages.GetThreadAsync(UserId, id, query, cancellationToken);
        return page is null ? NotFound() : Ok(page);
    }

    [HttpPost("threads/{id:guid}")]
    public async Task<ActionResult<DirectMessageResponse>> Send(Guid id,
        [FromBody] SendDirectMessageRequest request, CancellationToken cancellationToken)
    {
        var result = await messages.SendAsync(UserId, id, request.Body, cancellationToken);
        return result.Message is { } message ? StatusCode(StatusCodes.Status201Created, message)
            : Failure(result.Status);
    }

    private ActionResult Failure(MessageWriteStatus status) => status switch
    {
        MessageWriteStatus.Invalid => BadRequest(new { Message = "Write a message of 1 to 1000 characters or choose another member's listing." }),
        MessageWriteStatus.RateLimited => StatusCode(StatusCodes.Status429TooManyRequests,
            new { Message = "Please wait before sending more messages." }),
        MessageWriteStatus.Conflict => Conflict(new { Message = "This conversation changed. Reload it and try again." }),
        _ => NotFound()
    };

    private Guid UserId => Guid.Parse(User.FindFirstValue(JwtRegisteredClaimNames.Sub)!);
}
