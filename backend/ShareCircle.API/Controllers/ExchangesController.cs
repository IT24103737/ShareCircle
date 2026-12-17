using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.JsonWebTokens;
using ShareCircle.Application.DTOs.Exchanges;
using ShareCircle.Application.DTOs.Items;
using ShareCircle.Application.Interfaces;

namespace ShareCircle.API.Controllers;

[ApiController]
[Authorize]
[Route("api/exchanges")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class ExchangesController(IExchangeRequestService exchanges) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<ExchangeRequestResponse>> Create([FromBody] CreateExchangeRequest request,
        CancellationToken cancellationToken)
    {
        var result = await exchanges.CreateAsync(UserId, request, cancellationToken);
        return result.Request is { } created ? StatusCode(StatusCodes.Status201Created, created)
            : Failure(result.Status);
    }

    [HttpGet("outgoing")]
    public async Task<ActionResult<ExchangeRequestPage>> Outgoing([FromQuery] ListingPageQuery query,
        CancellationToken cancellationToken) => Ok(await exchanges.GetOutgoingAsync(UserId, query, cancellationToken));

    [HttpGet("incoming")]
    public async Task<ActionResult<ExchangeRequestPage>> Incoming([FromQuery] ListingPageQuery query,
        CancellationToken cancellationToken) => Ok(await exchanges.GetIncomingAsync(UserId, query, cancellationToken));

    [HttpPost("{id:guid}/approve")]
    public Task<ActionResult<ExchangeRequestResponse>> Approve(Guid id, CancellationToken cancellationToken) =>
        Apply(() => exchanges.ApproveAsync(UserId, id, cancellationToken));

    [HttpPost("{id:guid}/decline")]
    public Task<ActionResult<ExchangeRequestResponse>> Decline(Guid id, CancellationToken cancellationToken) =>
        Apply(() => exchanges.DeclineAsync(UserId, id, cancellationToken));

    [HttpPost("{id:guid}/cancel")]
    public Task<ActionResult<ExchangeRequestResponse>> Cancel(Guid id, CancellationToken cancellationToken) =>
        Apply(() => exchanges.CancelAsync(UserId, id, cancellationToken));

    [HttpPost("{id:guid}/confirm")]
    public Task<ActionResult<ExchangeRequestResponse>> Confirm(Guid id, CancellationToken cancellationToken) =>
        Apply(() => exchanges.ConfirmAsync(UserId, id, cancellationToken));

    private async Task<ActionResult<ExchangeRequestResponse>> Apply(Func<Task<ExchangeWriteResult>> action)
    {
        var result = await action();
        return result.Request is { } request ? Ok(request) : Failure(result.Status);
    }

    private ActionResult Failure(ExchangeWriteStatus status) => status switch
    {
        ExchangeWriteStatus.Invalid => BadRequest(new { Message = "Offer your own available exchange listing for another member's item." }),
        ExchangeWriteStatus.Conflict => Conflict(new { Message = "This exchange request or one of its listings has changed." }),
        _ => NotFound()
    };

    private Guid UserId => Guid.Parse(User.FindFirstValue(JwtRegisteredClaimNames.Sub)!);
}
