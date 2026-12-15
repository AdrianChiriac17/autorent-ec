using AutoRent.Application.Abstractions;
using AutoRent.Application.DTOs.Wishlist;
using AutoRent.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AutoRent.Api.Controllers;

[ApiController]
[Route("api/v1/wishlist")]
[Authorize]
[Produces("application/json")]
public sealed class WishlistController(WishlistService wishlistService, ICurrentUser currentUser) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<WishlistItemDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public Task<IReadOnlyList<WishlistItemDto>> List(
        [FromQuery] DateTimeOffset? startDate = null,
        [FromQuery] DateTimeOffset? endDate = null,
        CancellationToken ct = default) =>
        wishlistService.ListAsync(currentUser.RequiredUserId, startDate, endDate, ct);

    [HttpPost]
    [ProducesResponseType<WishlistItemDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<WishlistItemDto>> Add(AddWishlistItemRequest request, CancellationToken ct)
    {
        var item = await wishlistService.AddAsync(currentUser.RequiredUserId, request.CarId, ct);
        return CreatedAtAction(nameof(List), item);
    }

    [HttpDelete("{carId:long}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Remove(long carId, CancellationToken ct)
    {
        await wishlistService.RemoveAsync(currentUser.RequiredUserId, carId, ct);
        return NoContent();
    }
}
