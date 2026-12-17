using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.JsonWebTokens;
using ShareCircle.Application.DTOs.Profiles;
using ShareCircle.Application.Interfaces;

namespace ShareCircle.API.Controllers;

[ApiController]
[Route("api/reviews")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class ReviewsController(IReviewService reviews) : ControllerBase
{
    [HttpGet("members/{userId:guid}")]
    [AllowAnonymous]
    public async Task<ActionResult<MemberReviewPage>> Public(Guid userId, [FromQuery] int page,
        CancellationToken cancellationToken) => Ok(await reviews.GetPublicAsync(userId, page, cancellationToken));

    [HttpGet("opportunities")]
    [Authorize]
    public async Task<ActionResult<IReadOnlyList<ReviewOpportunity>>> Opportunities(CancellationToken cancellationToken) =>
        Ok(await reviews.GetOpportunitiesAsync(UserId, cancellationToken));

    [HttpPost]
    [Authorize]
    public async Task<ActionResult<MemberReviewResponse>> Create([FromBody] CreateReviewRequest request,
        CancellationToken cancellationToken)
    {
        var result = await reviews.CreateAsync(UserId, request, cancellationToken);
        return result.Status switch
        {
            ReviewWriteStatus.Saved => StatusCode(StatusCodes.Status201Created, result.Review),
            ReviewWriteStatus.AlreadyReviewed => Conflict(new { Message = "You already reviewed this transaction." }),
            _ => BadRequest(new { Message = "Complete a transaction with this member before reviewing them." })
        };
    }

    private Guid UserId => Guid.Parse(User.FindFirstValue(JwtRegisteredClaimNames.Sub)!);
}
