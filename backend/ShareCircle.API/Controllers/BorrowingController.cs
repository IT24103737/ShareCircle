using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.JsonWebTokens;
using ShareCircle.Application.DTOs.Borrowing;
using ShareCircle.Application.DTOs.Items;
using ShareCircle.Application.Interfaces;

namespace ShareCircle.API.Controllers;

[ApiController]
[Authorize]
[Route("api/borrowing")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class BorrowingController(IBorrowRequestService borrowing, IBorrowHandoverQrService qr) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<BorrowRequestResponse>> Create([FromBody] CreateBorrowRequest request,
        CancellationToken cancellationToken)
    {
        var result = await borrowing.CreateAsync(UserId, request, cancellationToken);
        return result.Request is { } created ? StatusCode(StatusCodes.Status201Created, created)
            : Failure(result.Status);
    }

    [HttpGet("outgoing")]
    public async Task<ActionResult<BorrowRequestPage>> Outgoing([FromQuery] ListingPageQuery query,
        CancellationToken cancellationToken)
    {
        return Ok(await borrowing.GetOutgoingAsync(UserId, query, cancellationToken));
    }

    [HttpGet("incoming")]
    public async Task<ActionResult<BorrowRequestPage>> Incoming([FromQuery] ListingPageQuery query,
        CancellationToken cancellationToken)
    {
        return Ok(await borrowing.GetIncomingAsync(UserId, query, cancellationToken));
    }

    [HttpGet("{id:guid}/photo")]
    public async Task<IActionResult> GetPhoto(Guid id, CancellationToken cancellationToken)
    {
        var photo = await borrowing.GetPhotoAsync(UserId, id, cancellationToken);
        if (photo is null) return NotFound();
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        Response.Headers["Cache-Control"] = "no-store";
        return File(photo, "image/png");
    }

    [HttpPost("{id:guid}/approve")]
    public Task<ActionResult<BorrowRequestResponse>> Approve(Guid id, CancellationToken cancellationToken) =>
        Apply(() => borrowing.ApproveAsync(UserId, id, cancellationToken));

    [HttpPost("{id:guid}/decline")]
    public Task<ActionResult<BorrowRequestResponse>> Decline(Guid id, CancellationToken cancellationToken) =>
        Apply(() => borrowing.DeclineAsync(UserId, id, cancellationToken));

    [HttpPost("{id:guid}/cancel")]
    public Task<ActionResult<BorrowRequestResponse>> Cancel(Guid id, CancellationToken cancellationToken) =>
        Apply(() => borrowing.CancelAsync(UserId, id, cancellationToken));

    [HttpPost("{id:guid}/handover/confirm-owner")]
    public Task<ActionResult<BorrowRequestResponse>> ConfirmOwnerHandover(Guid id, CancellationToken cancellationToken) =>
        Apply(() => borrowing.ConfirmOwnerHandoverAsync(UserId, id, cancellationToken));

    [HttpPost("{id:guid}/handover/confirm-receipt")]
    public Task<ActionResult<BorrowRequestResponse>> ConfirmBorrowerReceipt(Guid id, CancellationToken cancellationToken) =>
        Apply(() => borrowing.ConfirmBorrowerReceiptAsync(UserId, id, cancellationToken));

    [HttpGet("{id:guid}/handover/qr")]
    public async Task<ActionResult<BorrowHandoverQr>> HandoverQr(Guid id, CancellationToken cancellationToken)
    {
        var result = await qr.IssueAsync(UserId, id, cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpPost("{id:guid}/handover/qr/redeem")]
    public Task<ActionResult<BorrowRequestResponse>> RedeemHandoverQr(Guid id,
        [FromBody] RedeemBorrowHandoverQr request, CancellationToken cancellationToken) =>
        Apply(() => qr.RedeemAsync(UserId, id, request.Token, cancellationToken));

    [HttpPost("{id:guid}/return/request")]
    public Task<ActionResult<BorrowRequestResponse>> RequestReturn(Guid id, CancellationToken cancellationToken) =>
        Apply(() => borrowing.RequestReturnAsync(UserId, id, cancellationToken));

    [HttpPost("{id:guid}/return/confirm")]
    public Task<ActionResult<BorrowRequestResponse>> ConfirmReturn(Guid id, CancellationToken cancellationToken) =>
        Apply(() => borrowing.ConfirmReturnAsync(UserId, id, cancellationToken));

    [HttpPost("{id:guid}/return/condition")]
    public Task<ActionResult<BorrowRequestResponse>> ReportReturnCondition(Guid id,
        [FromBody] ReturnConditionInput input, CancellationToken cancellationToken) =>
        Apply(() => borrowing.ReportReturnConditionAsync(UserId, id, input, cancellationToken));

    [HttpPost("{id:guid}/return/condition/borrower")]
    public Task<ActionResult<BorrowRequestResponse>> ReportBorrowerReturnCondition(Guid id,
        [FromBody] ReturnConditionInput input, CancellationToken cancellationToken) =>
        Apply(() => borrowing.ReportBorrowerReturnConditionAsync(UserId, id, input, cancellationToken));

    [HttpGet("{id:guid}/return/qr")]
    public async Task<ActionResult<BorrowHandoverQr>> ReturnQr(Guid id, CancellationToken cancellationToken)
    {
        var result = await qr.IssueReturnAsync(UserId, id, cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpPost("{id:guid}/return/qr/redeem")]
    public Task<ActionResult<BorrowRequestResponse>> RedeemReturnQr(Guid id,
        [FromBody] RedeemBorrowHandoverQr request, CancellationToken cancellationToken) =>
        Apply(() => qr.RedeemReturnAsync(UserId, id, request.Token, cancellationToken));

    private async Task<ActionResult<BorrowRequestResponse>> Apply(Func<Task<BorrowWriteResult>> action)
    {
        var result = await action();
        return result.Request is { } request ? Ok(request) : Failure(result.Status);
    }

    private ActionResult Failure(BorrowWriteStatus status) => status switch
    {
        BorrowWriteStatus.Invalid => BadRequest(new { Message = "Choose a future date range for another member's available borrowing item." }),
        BorrowWriteStatus.Conflict => Conflict(new { Message = "This item is on loan, or its dates overlap an approved reservation. Try again after the return is confirmed." }),
        _ => NotFound()
    };

    private Guid UserId => Guid.Parse(User.FindFirstValue(JwtRegisteredClaimNames.Sub)!);
}
