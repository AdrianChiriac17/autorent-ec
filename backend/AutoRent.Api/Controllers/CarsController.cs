using AutoRent.Application.DTOs.Catalog;
using AutoRent.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AutoRent.Api.Controllers;

[ApiController]
[Route("api/v1/cars")]
[AllowAnonymous]
[Produces("application/json")]
public sealed class CarsController(CarFilterService filterService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<CarSummaryDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public Task<IReadOnlyList<CarSummaryDto>> List(
        [FromQuery] long? carModelId = null,
        [FromQuery] string[]? featureIds = null,
        [FromQuery] DateTimeOffset? startDate = null,
        [FromQuery] DateTimeOffset? endDate = null,
        [FromQuery] bool onlyAvailable = false,
        CancellationToken ct = default)
    {
        var parsedFeatures = CarFilterService.ParseFeatureIds(featureIds);
        return filterService.FilterCarsAsync(
            new CarFilterQuery(carModelId, parsedFeatures, startDate, endDate, onlyAvailable),
            ct);
    }

    [HttpGet("{id:long}")]
    [ProducesResponseType<CarDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<CarDetailDto> GetById(
        long id,
        [FromQuery] DateTimeOffset? startDate = null,
        [FromQuery] DateTimeOffset? endDate = null,
        CancellationToken ct = default) =>
        filterService.GetCarByIdAsync(id, startDate, endDate, ct);

    [HttpGet("by-plate/{plate}")]
    [ProducesResponseType<CarDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<CarDetailDto> GetByPlate(
        string plate,
        [FromQuery] DateTimeOffset? startDate = null,
        [FromQuery] DateTimeOffset? endDate = null,
        CancellationToken ct = default) =>
        filterService.GetCarByPlateAsync(plate, startDate, endDate, ct);
}
