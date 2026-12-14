using AutoRent.Application.DTOs.Catalog;
using AutoRent.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AutoRent.Api.Controllers;

[ApiController]
[Route("api/v1/extra-options")]
[AllowAnonymous]
[Produces("application/json")]
public sealed class ExtraOptionsController(CarCatalogService catalogService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<ExtraOptionDto>>(StatusCodes.Status200OK)]
    public Task<IReadOnlyList<ExtraOptionDto>> List(CancellationToken ct) =>
        catalogService.ListExtraOptionsAsync(ct);
}
