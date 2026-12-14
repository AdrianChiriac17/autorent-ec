using AutoRent.Application.DTOs.Catalog;
using AutoRent.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AutoRent.Api.Controllers;

[ApiController]
[Route("api/v1/car-brands")]
[AllowAnonymous]
[Produces("application/json")]
public sealed class CarBrandsController(CarCatalogService catalogService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<CarBrandDto>>(StatusCodes.Status200OK)]
    public Task<IReadOnlyList<CarBrandDto>> List(CancellationToken ct) =>
        catalogService.ListBrandsAsync(ct);
}
