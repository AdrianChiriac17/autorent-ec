using AutoRent.Api.Extensions;
using AutoRent.Application.Common;
using AutoRent.Application.DTOs.Admin;
using AutoRent.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AutoRent.Api.Controllers.Admin;

[ApiController]
[Route("api/v1/admin/orders")]
[Authorize(Policy = AccessPolicies.Admin)]
[Produces("application/json")]
public sealed class OrdersController(AdminOrderService adminOrderService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<PagedResult<AdminOrderSummaryDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public Task<PagedResult<AdminOrderSummaryDto>> List(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? status = null,
        [FromQuery] string? search = null,
        CancellationToken ct = default) =>
        adminOrderService.ListOrdersAsync(page, pageSize, status, search, ct);

    [HttpPatch("{id:long}/status")]
    [ProducesResponseType<AdminOrderSummaryDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public Task<AdminOrderSummaryDto> UpdateStatus(
        long id,
        UpdateAdminOrderStatusRequest request,
        CancellationToken ct = default) =>
        adminOrderService.UpdateOrderStatusAsync(id, request, ct);
}
