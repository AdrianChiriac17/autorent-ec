using AutoRent.Application.Abstractions;
using AutoRent.Application.DTOs.Cart;
using AutoRent.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AutoRent.Api.Controllers;

[ApiController]
[Route("api/v1/cart")]
[Authorize]
[Produces("application/json")]
public sealed class CartController(CartService cartService, ICurrentUser currentUser) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<CartDto>(StatusCodes.Status200OK)]
    public Task<CartDto> Get(CancellationToken ct) =>
        cartService.GetCartAsync(currentUser.RequiredUserId, ct);

    [HttpPost("items")]
    [ProducesResponseType<CartDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CartDto>> AddItem(AddCartItemRequest request, CancellationToken ct)
    {
        var cart = await cartService.AddItemAsync(currentUser.RequiredUserId, request, ct);
        return CreatedAtAction(nameof(Get), cart);
    }

    [HttpPut("items/{id:long}")]
    [ProducesResponseType<CartDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public Task<CartDto> UpdateItem(long id, UpdateCartItemRequest request, CancellationToken ct) =>
        cartService.UpdateItemAsync(currentUser.RequiredUserId, id, request, ct);

    [HttpDelete("items/{id:long}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RemoveItem(long id, CancellationToken ct)
    {
        await cartService.RemoveItemAsync(currentUser.RequiredUserId, id, ct);
        return NoContent();
    }
}
