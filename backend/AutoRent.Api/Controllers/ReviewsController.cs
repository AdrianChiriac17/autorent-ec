using AutoRent.Application.Abstractions;
using AutoRent.Application.DTOs.Reviews;
using AutoRent.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AutoRent.Api.Controllers;

[ApiController]
[Route("api/v1/car-models/{carModelId:long}/reviews")]
[Produces("application/json")]
public sealed class ReviewsController(ReviewService reviewService, ICurrentUser currentUser) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType<ModelReviewsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<ModelReviewsDto> List(
        long carModelId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken ct = default) =>
        reviewService.ListModelReviewsAsync(carModelId, currentUser.UserId, page, pageSize, ct);

    [HttpPost]
    [Authorize]
    [ProducesResponseType<ReviewDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ReviewDto>> Create(
        long carModelId,
        CreateReviewRequest request,
        CancellationToken ct = default)
    {
        var created = await reviewService.CreateModelReviewAsync(carModelId, currentUser.RequiredUserId, request, ct);
        return CreatedAtAction(nameof(List), new { carModelId }, created);
    }
}
