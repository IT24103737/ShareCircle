using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.JsonWebTokens;
using ShareCircle.Application.DTOs.Items;
using ShareCircle.Application.Interfaces;

namespace ShareCircle.API.Controllers;

[ApiController]
[Authorize]
[Route("api/listings")]
public sealed class ListingsController(IItemCatalogService catalog) : ControllerBase
{
    [AllowAnonymous]
    [HttpGet]
    public async Task<ActionResult<ListingPage>> Discover([FromQuery] ListingQuery query, CancellationToken cancellationToken)
    {
        return Ok(await catalog.DiscoverAsync(query, cancellationToken));
    }

    [AllowAnonymous]
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ListingResponse>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var listing = await catalog.GetPublicListingAsync(id, cancellationToken);
        return listing is null ? NotFound() : Ok(listing);
    }

    [AllowAnonymous]
    [HttpGet("{id:guid}/history")]
    public async Task<ActionResult<ListingHistory>> GetHistory(Guid id, CancellationToken cancellationToken)
    {
        var history = await catalog.GetPublicHistoryAsync(id, cancellationToken);
        return history is null ? NotFound() : Ok(history);
    }

    [AllowAnonymous]
    [HttpGet("{id:guid}/photo")]
    public async Task<IActionResult> GetPhoto(Guid id, CancellationToken cancellationToken)
    {
        var photo = await catalog.GetPublicPhotoAsync(id, cancellationToken);
        if (photo is null) return NotFound();
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        Response.Headers["Cache-Control"] = "no-store";
        return File(photo, "image/png");
    }

    [HttpPut("{id:guid}/photo")]
    [RequestSizeLimit(6 * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 6 * 1024 * 1024)]
    public async Task<IActionResult> UploadPhoto(Guid id, [FromForm] IFormFile photo, CancellationToken cancellationToken)
    {
        if (photo is null || photo.Length is <= 0 or > 5 * 1024 * 1024)
        {
            return BadRequest(new { Message = "Choose a PNG image smaller than 5 MB." });
        }

        await using var stream = new MemoryStream((int)photo.Length);
        await photo.CopyToAsync(stream, cancellationToken);
        var status = await catalog.SavePhotoAsync(OwnerId, id, stream.ToArray(), cancellationToken);
        return status switch
        {
            ListingWriteStatus.Saved => NoContent(),
            ListingWriteStatus.InvalidPhoto => BadRequest(new { Message = "Choose a valid PNG image up to 4096 pixels on each side." }),
            ListingWriteStatus.Conflict => Conflict(new { Message = "The listing changed. Reload it and try again." }),
            _ => NotFound()
        };
    }

    [HttpDelete("{id:guid}/photo")]
    public async Task<IActionResult> RemovePhoto(Guid id, CancellationToken cancellationToken)
    {
        var status = await catalog.RemovePhotoAsync(OwnerId, id, cancellationToken);
        return status == ListingWriteStatus.Saved ? NoContent() : WriteFailure(status);
    }

    [HttpGet("mine")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<ActionResult<ListingPage>> Mine([FromQuery] ListingPageQuery query, CancellationToken cancellationToken)
    {
        return Ok(await catalog.GetOwnerListingsAsync(OwnerId, query, cancellationToken));
    }

    [HttpPost]
    public async Task<ActionResult<ListingResponse>> Create([FromBody] ListingRequest request, CancellationToken cancellationToken)
    {
        var result = await catalog.CreateAsync(OwnerId, request, cancellationToken);
        return result.Listing is { } listing
            ? CreatedAtAction(nameof(GetById), new { id = listing.Id }, listing)
            : WriteFailure(result.Status);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<ListingResponse>> Update(Guid id, [FromBody] ListingRequest request, CancellationToken cancellationToken)
    {
        var result = await catalog.UpdateAsync(OwnerId, id, request, cancellationToken);
        return result.Listing is { } listing ? Ok(listing) : WriteFailure(result.Status);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Archive(Guid id, CancellationToken cancellationToken)
    {
        var status = await catalog.ArchiveAsync(OwnerId, id, cancellationToken);
        return status == ListingWriteStatus.Saved ? NoContent() : WriteFailure(status);
    }

    [HttpPost("{id:guid}/restore")]
    public async Task<IActionResult> Restore(Guid id, CancellationToken cancellationToken)
    {
        var status = await catalog.RestoreAsync(OwnerId, id, cancellationToken);
        return status == ListingWriteStatus.Saved ? NoContent() : WriteFailure(status);
    }

    private Guid OwnerId => Guid.Parse(User.FindFirstValue(JwtRegisteredClaimNames.Sub)!);

    private ActionResult WriteFailure(ListingWriteStatus status) => status switch
    {
        ListingWriteStatus.InvalidCategory => BadRequest(new { Message = "Select an active item category." }),
        ListingWriteStatus.Transferred => Conflict(new { Message = "An item already donated or exchanged cannot be relisted by its former owner." }),
        ListingWriteStatus.Conflict => Conflict(new { Message = "The listing changed. Reload it and try again." }),
        _ => NotFound()
    };
}
