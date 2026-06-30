using Horoscopo.Api.Extensions;
using Horoscopo.Application.Commands;
using Horoscopo.Application.Dispatcher;
using Horoscopo.Application.DTOs;
using Horoscopo.Application.Queries;
using Horoscopo.Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Horoscopo.Api.Controllers;

[ApiController]
[Route("api/profile")]
[Authorize]
public sealed class ProfileController : ControllerBase
{
    private readonly IDispatcher _dispatcher;

    public ProfileController(IDispatcher dispatcher) => _dispatcher = dispatcher;

    /// <summary>Get the authenticated user's profile.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(UserDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetProfile(CancellationToken ct)
    {
        var userId = User.GetUserId();
        var result = await _dispatcher.SendAsync<Result<UserDto>>(new GetProfileQuery(userId), ct);

        if (!result.IsSuccess)
            return Problem(detail: result.Error!, statusCode: 404);

        return Ok(result.Value);
    }

    /// <summary>Update profile. Username cannot be changed.</summary>
    [HttpPut]
    [ProducesResponseType(typeof(UserDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> UpdateProfile([FromBody] UpdateProfileRequest request, CancellationToken ct)
    {
        var userId = User.GetUserId();
        var result = await _dispatcher.SendAsync<Result<UserDto>>(
            new UpdateProfileCommand(
                userId,
                request.Email,
                request.BirthDate,
                request.CurrentPassword,
                request.NewPassword), ct);

        if (!result.IsSuccess)
            return Problem(detail: result.Error!, statusCode: 400);

        return Ok(result.Value);
    }
}
