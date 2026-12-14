using AutoRent.Application.Common;
using AutoRent.Application.DTOs.Catalog;
using AutoRent.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AutoRent.Api.Controllers;

[ApiController]
[Route("api/v1/car-models")]
[AllowAnonymous]
[Produces("application/json")]
public sealed class CarModelsController(CarCatalogService catalogService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<PagedResult<CarModelSummaryDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public Task<PagedResult<CarModelSummaryDto>> List(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = CarCatalogService.DefaultPageSize,
        [FromQuery] string? search = null,
        [FromQuery] long? brandId = null,
        [FromQuery] decimal? minPrice = null,
        [FromQuery] decimal? maxPrice = null,
        [FromQuery] short? seats = null,
        [FromQuery] DateTimeOffset? startDate = null,
        [FromQuery] DateTimeOffset? endDate = null,
        [FromQuery] bool onlyAvailable = false,
        [FromQuery] string[]? featureIds = null,
        [FromQuery] string? sort = null,
        CancellationToken ct = default)
    {
        var parsedFeatures = CarFilterService.ParseFeatureIds(featureIds);
        return catalogService.ListModelsAsync(
            new CarModelQuery(
                page,
                pageSize,
                search,
                brandId,
                minPrice,
                maxPrice,
                seats,
                startDate,
                endDate,
                onlyAvailable,
                parsedFeatures,
                sort),
            ct);
    }

    [HttpGet("{id:long}")]
    [ProducesResponseType<CarModelDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<CarModelDetailDto> GetById(
        long id,
        [FromQuery] DateTimeOffset? startDate = null,
        [FromQuery] DateTimeOffset? endDate = null,
        CancellationToken ct = default) =>
        catalogService.GetModelByIdAsync(id, startDate, endDate, ct);
}
