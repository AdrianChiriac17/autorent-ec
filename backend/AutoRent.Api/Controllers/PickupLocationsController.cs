using AutoRent.Application.DTOs.Checkout;
using AutoRent.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AutoRent.Api.Controllers;

[ApiController]
[Route("api/v1/pickup-locations")]
[AllowAnonymous]
[Produces("application/json")]
public sealed class PickupLocationsController(CheckoutService checkoutService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<PickupLocationDto>>(StatusCodes.Status200OK)]
    public Task<IReadOnlyList<PickupLocationDto>> List(CancellationToken ct) =>
        checkoutService.ListPickupLocationsAsync(ct);
}
