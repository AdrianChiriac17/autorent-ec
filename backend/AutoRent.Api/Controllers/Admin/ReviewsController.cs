using AutoRent.Api.Extensions;
using AutoRent.Application.Common;
using AutoRent.Application.DTOs.Reviews;
using AutoRent.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AutoRent.Api.Controllers.Admin;

[ApiController]
[Route("api/v1/admin/reviews")]
[Authorize(Policy = AccessPolicies.Admin)]
[Produces("application/json")]
public sealed class ReviewsController(ReviewService reviewService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<PagedResult<AdminReviewDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public Task<PagedResult<AdminReviewDto>> List(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] bool? isHidden = null,
        [FromQuery] string? search = null,
        CancellationToken ct = default) =>
        reviewService.ListAdminReviewsAsync(page, pageSize, isHidden, search, ct);

    [HttpPatch("{id:long}/visibility")]
    [ProducesResponseType<AdminReviewDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<AdminReviewDto> UpdateVisibility(
        long id,
        UpdateReviewVisibilityRequest request,
        CancellationToken ct = default) =>
        reviewService.SetVisibilityAsync(id, request.IsHidden, ct);
}
