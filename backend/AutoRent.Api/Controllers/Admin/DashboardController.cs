using AutoRent.Api.Extensions;
using AutoRent.Application.DTOs.Admin;
using AutoRent.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AutoRent.Api.Controllers.Admin;

[ApiController]
[Route("api/v1/admin/dashboard")]
[Authorize(Policy = AccessPolicies.Admin)]
[Produces("application/json")]
public sealed class DashboardController(AdminDashboardService adminDashboardService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<AdminDashboardDto>(StatusCodes.Status200OK)]
    public Task<AdminDashboardDto> Get(CancellationToken ct = default) =>
        adminDashboardService.GetDashboardAsync(ct);
}
