using Horoscopo.Application.Commands;
using Horoscopo.Application.Dispatcher;
using Horoscopo.Application.DTOs;
using Horoscopo.Domain.Common;
using Microsoft.AspNetCore.Mvc;

namespace Horoscopo.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController : ControllerBase
{
    private readonly IDispatcher _dispatcher;

    public AuthController(IDispatcher dispatcher) => _dispatcher = dispatcher;

    /// <summary>Register a new user account.</summary>
    [HttpPost("register")]
    [ProducesResponseType(typeof(UserDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request, CancellationToken ct)
    {
        var result = await _dispatcher.SendAsync<Result<UserDto>>(
            new RegisterUserCommand(request.Username, request.Email, request.BirthDate, request.Password), ct);

        if (!result.IsSuccess)
        {
            var error = result.Error!;
            if (error.Contains("already", StringComparison.OrdinalIgnoreCase) ||
                error.Contains("taken", StringComparison.OrdinalIgnoreCase))
                return Problem(detail: error, statusCode: 409);

            return Problem(detail: error, statusCode: 400);
        }

        return Created(string.Empty, result.Value);
    }

    /// <summary>Authenticate and receive a JWT token.</summary>
    [HttpPost("login")]
    [ProducesResponseType(typeof(TokenDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken ct)
    {
        var result = await _dispatcher.SendAsync<Result<TokenDto>>(
            new LoginCommand(request.Email, request.Password), ct);

        if (!result.IsSuccess)
            return Problem(detail: result.Error!, statusCode: 401);

        return Ok(result.Value);
    }
}
