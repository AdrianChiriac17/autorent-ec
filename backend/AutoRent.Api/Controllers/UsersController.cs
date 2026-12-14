using AutoRent.Application.Abstractions;
using AutoRent.Application.DTOs.Auth;
using AutoRent.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AutoRent.Api.Controllers;

[ApiController]
[Route("api/v1/users")]
[Authorize]
[Produces("application/json")]
public sealed class UsersController(AuthService authService, ICurrentUser currentUser) : ControllerBase
{
    [HttpPut("me")]
    [ProducesResponseType<UserProfileDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public Task<UserProfileDto> UpdateMe(UpdateProfileRequest request, CancellationToken ct) =>
        authService.UpdateProfileAsync(currentUser.RequiredUserId, request, ct);
}
