using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.JsonWebTokens;
using ShareCircle.Application.DTOs.Donations;
using ShareCircle.Application.DTOs.Items;
using ShareCircle.Application.Interfaces;

namespace ShareCircle.API.Controllers;

[ApiController]
[Authorize]
[Route("api/donations")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class DonationsController(IDonationRequestService donations) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<DonationRequestResponse>> Create([FromBody] CreateDonationRequest request,
        CancellationToken cancellationToken)
    {
        var result = await donations.CreateAsync(UserId, request.ListingId, cancellationToken);
        return result.Request is { } created ? StatusCode(StatusCodes.Status201Created, created)
            : Failure(result.Status);
    }

    [HttpGet("outgoing")]
    public async Task<ActionResult<DonationRequestPage>> Outgoing([FromQuery] ListingPageQuery query,
        CancellationToken cancellationToken) => Ok(await donations.GetOutgoingAsync(UserId, query, cancellationToken));

    [HttpGet("incoming")]
    public async Task<ActionResult<DonationRequestPage>> Incoming([FromQuery] ListingPageQuery query,
        CancellationToken cancellationToken) => Ok(await donations.GetIncomingAsync(UserId, query, cancellationToken));

    [HttpPost("{id:guid}/approve")]
    public Task<ActionResult<DonationRequestResponse>> Approve(Guid id, CancellationToken cancellationToken) =>
        Apply(() => donations.ApproveAsync(UserId, id, cancellationToken));

    [HttpPost("{id:guid}/decline")]
    public Task<ActionResult<DonationRequestResponse>> Decline(Guid id, CancellationToken cancellationToken) =>
        Apply(() => donations.DeclineAsync(UserId, id, cancellationToken));

    [HttpPost("{id:guid}/cancel")]
    public Task<ActionResult<DonationRequestResponse>> Cancel(Guid id, CancellationToken cancellationToken) =>
        Apply(() => donations.CancelAsync(UserId, id, cancellationToken));

    [HttpPost("{id:guid}/handover/confirm-owner")]
    public Task<ActionResult<DonationRequestResponse>> ConfirmHandover(Guid id, CancellationToken cancellationToken) =>
        Apply(() => donations.ConfirmHandoverAsync(UserId, id, cancellationToken));

    [HttpPost("{id:guid}/handover/confirm-receipt")]
    public Task<ActionResult<DonationRequestResponse>> ConfirmReceipt(Guid id, CancellationToken cancellationToken) =>
        Apply(() => donations.ConfirmReceiptAsync(UserId, id, cancellationToken));

    private async Task<ActionResult<DonationRequestResponse>> Apply(Func<Task<DonationWriteResult>> action)
    {
        var result = await action();
        return result.Request is { } request ? Ok(request) : Failure(result.Status);
    }

    private ActionResult Failure(DonationWriteStatus status) => status switch
    {
        DonationWriteStatus.Invalid => BadRequest(new { Message = "Choose another member's donation listing." }),
        DonationWriteStatus.Conflict => Conflict(new { Message = "This donation request or listing has changed." }),
        _ => NotFound()
    };

    private Guid UserId => Guid.Parse(User.FindFirstValue(JwtRegisteredClaimNames.Sub)!);
}

public sealed record CreateDonationRequest(Guid ListingId);
