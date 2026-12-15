using AutoRent.Api.Extensions;
using AutoRent.Application.Common;
using AutoRent.Application.DTOs.Admin;
using AutoRent.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AutoRent.Api.Controllers.Admin;

[ApiController]
[Route("api/v1/admin")]
[Authorize(Policy = AccessPolicies.Admin)]
[Produces("application/json")]
public sealed class FleetController(AdminFleetService adminFleetService) : ControllerBase
{
    // --- Brands ---

    [HttpGet("car-brands")]
    [ProducesResponseType<IReadOnlyList<AdminCarBrandDto>>(StatusCodes.Status200OK)]
    public Task<IReadOnlyList<AdminCarBrandDto>> ListBrands(CancellationToken ct = default) =>
        adminFleetService.ListBrandsAsync(ct);

    [HttpPost("car-brands")]
    [ProducesResponseType<AdminCarBrandDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AdminCarBrandDto>> CreateBrand(CreateCarBrandRequest request, CancellationToken ct = default)
    {
        var created = await adminFleetService.CreateBrandAsync(request, ct);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    // --- Car Models ---

    [HttpGet("car-models")]
    [ProducesResponseType<IReadOnlyList<AdminCarModelDto>>(StatusCodes.Status200OK)]
    public Task<IReadOnlyList<AdminCarModelDto>> ListModels(
        [FromQuery] string? search = null,
        CancellationToken ct = default) =>
        adminFleetService.ListModelsAsync(search, ct);

    [HttpPost("car-models")]
    [ProducesResponseType<AdminCarModelDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AdminCarModelDto>> CreateModel(UpsertCarModelRequest request, CancellationToken ct = default)
    {
        var created = await adminFleetService.CreateModelAsync(request, ct);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpPut("car-models/{id:long}")]
    [ProducesResponseType<AdminCarModelDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public Task<AdminCarModelDto> UpdateModel(long id, UpsertCarModelRequest request, CancellationToken ct = default) =>
        adminFleetService.UpdateModelAsync(id, request, ct);

    [HttpPatch("car-models/{id:long}/active")]
    [ProducesResponseType<AdminCarModelDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<AdminCarModelDto> SetModelActive(
        long id,
        ToggleCarModelActiveRequest request,
        CancellationToken ct = default) =>
        adminFleetService.SetModelActiveAsync(id, request.IsActive, ct);

    // --- Car Model Images (Supabase Storage / local fallback) ---

    [HttpPost("car-models/{id:long}/images")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(6_000_000)]
    [ProducesResponseType<AdminCarModelImageDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AdminCarModelImageDto>> UploadModelImage(
        long id,
        IFormFile? file,
        [FromForm] bool isPrimary = false,
        CancellationToken ct = default)
    {
        if (file is null || file.Length == 0)
        {
            throw AppException.Validation("storage.empty_file", "An image file is required.");
        }

        await using var stream = file.OpenReadStream();
        var uploaded = await adminFleetService.UploadModelImageAsync(id, stream, file.ContentType, isPrimary, ct);
        return StatusCode(StatusCodes.Status201Created, uploaded);
    }

    [HttpPatch("car-models/{id:long}/images/{imageId:long}/primary")]
    [ProducesResponseType<IReadOnlyList<AdminCarModelImageDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<IReadOnlyList<AdminCarModelImageDto>> SetPrimaryImage(
        long id,
        long imageId,
        CancellationToken ct = default) =>
        adminFleetService.SetPrimaryImageAsync(id, imageId, ct);

    [HttpDelete("car-models/{id:long}/images/{imageId:long}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteModelImage(long id, long imageId, CancellationToken ct = default)
    {
        await adminFleetService.DeleteModelImageAsync(id, imageId, ct);
        return NoContent();
    }

    // --- Physical Cars ---

    [HttpGet("cars")]
    [ProducesResponseType<IReadOnlyList<AdminCarDto>>(StatusCodes.Status200OK)]
    public Task<IReadOnlyList<AdminCarDto>> ListCars(
        [FromQuery] string? search = null,
        [FromQuery] long? carModelId = null,
        CancellationToken ct = default) =>
        adminFleetService.ListCarsAsync(search, carModelId, ct);

    [HttpPost("cars")]
    [ProducesResponseType<AdminCarDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AdminCarDto>> CreateCar(CreateCarRequest request, CancellationToken ct = default)
    {
        var created = await adminFleetService.CreateCarAsync(request, ct);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpPut("cars/{id:long}")]
    [ProducesResponseType<AdminCarDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public Task<AdminCarDto> UpdateCar(long id, UpdateCarRequest request, CancellationToken ct = default) =>
        adminFleetService.UpdateCarAsync(id, request, ct);

    [HttpPatch("cars/{id:long}/status")]
    [ProducesResponseType<AdminCarDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<AdminCarDto> UpdateCarStatus(long id, UpdateCarStatusRequest request, CancellationToken ct = default) =>
        adminFleetService.UpdateCarStatusAsync(id, request, ct);

    // --- Maintenance Blocks ---

    [HttpGet("cars/{carId:long}/maintenance-blocks")]
    [ProducesResponseType<IReadOnlyList<AdminMaintenanceBlockDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<IReadOnlyList<AdminMaintenanceBlockDto>> ListMaintenanceBlocks(long carId, CancellationToken ct = default) =>
        adminFleetService.ListMaintenanceBlocksAsync(carId, ct);

    [HttpPost("cars/{carId:long}/maintenance-blocks")]
    [ProducesResponseType<AdminMaintenanceBlockDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AdminMaintenanceBlockDto>> CreateMaintenanceBlock(
        long carId,
        CreateMaintenanceBlockRequest request,
        CancellationToken ct = default)
    {
        var created = await adminFleetService.CreateMaintenanceBlockAsync(carId, request, ct);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpDelete("cars/{carId:long}/maintenance-blocks/{blockId:long}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteMaintenanceBlock(long carId, long blockId, CancellationToken ct = default)
    {
        await adminFleetService.DeleteMaintenanceBlockAsync(carId, blockId, ct);
        return NoContent();
    }

    // --- Extra Options ---

    [HttpGet("extra-options")]
    [ProducesResponseType<IReadOnlyList<AdminExtraOptionDto>>(StatusCodes.Status200OK)]
    public Task<IReadOnlyList<AdminExtraOptionDto>> ListExtraOptions(CancellationToken ct = default) =>
        adminFleetService.ListExtraOptionsAsync(ct);

    [HttpPost("extra-options")]
    [ProducesResponseType<AdminExtraOptionDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<AdminExtraOptionDto>> CreateExtraOption(
        UpsertExtraOptionRequest request,
        CancellationToken ct = default)
    {
        var created = await adminFleetService.CreateExtraOptionAsync(request, ct);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpPut("extra-options/{id:long}")]
    [ProducesResponseType<AdminExtraOptionDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<AdminExtraOptionDto> UpdateExtraOption(
        long id,
        UpsertExtraOptionRequest request,
        CancellationToken ct = default) =>
        adminFleetService.UpdateExtraOptionAsync(id, request, ct);
}
