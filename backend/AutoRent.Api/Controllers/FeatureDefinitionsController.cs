using AutoRent.Application.DTOs.Catalog;
using AutoRent.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AutoRent.Api.Controllers;

[ApiController]
[Route("api/v1/feature-definitions")]
[AllowAnonymous]
[Produces("application/json")]
public sealed class FeatureDefinitionsController(CarCatalogService catalogService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<FeatureDefinitionDto>>(StatusCodes.Status200OK)]
    public Task<IReadOnlyList<FeatureDefinitionDto>> List(CancellationToken ct) =>
        catalogService.ListFeatureDefinitionsAsync(ct);
}
