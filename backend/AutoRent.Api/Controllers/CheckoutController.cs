using AutoRent.Application.Abstractions;
using AutoRent.Application.DTOs.Checkout;
using AutoRent.Application.DTOs.Orders;
using AutoRent.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AutoRent.Api.Controllers;

[ApiController]
[Route("api/v1/checkout")]
[Authorize]
[Produces("application/json")]
public sealed class CheckoutController(CheckoutService checkoutService, ICurrentUser currentUser) : ControllerBase
{
    [HttpPost("preview")]
    [ProducesResponseType<CheckoutPreviewDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public Task<CheckoutPreviewDto> Preview(CheckoutPreviewRequest request, CancellationToken ct) =>
        checkoutService.PreviewAsync(currentUser.RequiredUserId, request, ct);

    [HttpPost("orders")]
    [ProducesResponseType<OrderDetailDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<OrderDetailDto>> PlaceOrder(PlaceOrderRequest request, CancellationToken ct)
    {
        var order = await checkoutService.PlaceOrderAsync(currentUser.RequiredUserId, request, ct);
        return CreatedAtAction(
            nameof(OrdersController.GetById),
            "Orders",
            new { id = order.Id },
            order);
    }
}
