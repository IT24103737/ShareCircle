using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.JsonWebTokens;
using ShareCircle.Application.DTOs.Items;
using ShareCircle.Application.Interfaces;

namespace ShareCircle.API.Controllers;

[ApiController]
[Authorize]
[Route("api/wishlist")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class WishlistController(IItemCatalogService catalog) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ListingPage>> Get([FromQuery] ListingPageQuery query, CancellationToken cancellationToken)
    {
        return Ok(await catalog.GetWishlistAsync(UserId, query, cancellationToken));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> IsSaved(Guid id, CancellationToken cancellationToken)
    {
        return Ok(new { IsSaved = await catalog.IsWishlistedAsync(UserId, id, cancellationToken) });
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Save(Guid id, CancellationToken cancellationToken)
    {
        var status = await catalog.AddToWishlistAsync(UserId, id, cancellationToken);
        return status == ListingWriteStatus.Saved ? NoContent() : NotFound();
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Remove(Guid id, CancellationToken cancellationToken)
    {
        await catalog.RemoveFromWishlistAsync(UserId, id, cancellationToken);
        return NoContent();
    }

    private Guid UserId => Guid.Parse(User.FindFirstValue(JwtRegisteredClaimNames.Sub)!);
}
