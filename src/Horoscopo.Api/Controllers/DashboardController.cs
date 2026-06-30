using Horoscopo.Api.Extensions;
using Horoscopo.Application.Dispatcher;
using Horoscopo.Application.DTOs;
using Horoscopo.Application.Queries;
using Horoscopo.Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Horoscopo.Api.Controllers;

[ApiController]
[Route("api/dashboard")]
[Authorize]
public sealed class DashboardController : ControllerBase
{
    private readonly IDispatcher _dispatcher;

    public DashboardController(IDispatcher dispatcher) => _dispatcher = dispatcher;

    /// <summary>Get today's horoscope, zodiac sign, and days until next birthday.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(DashboardDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> GetDashboard(CancellationToken ct)
    {
        var userId = User.GetUserId();
        var result = await _dispatcher.SendAsync<Result<DashboardDto>>(new GetDashboardQuery(userId), ct);

        if (!result.IsSuccess)
            return Problem(detail: result.Error!, statusCode: 503);

        return Ok(result.Value);
    }
}
