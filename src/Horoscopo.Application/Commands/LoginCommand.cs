using Horoscopo.Application.Dispatcher;
using Horoscopo.Application.DTOs;
using Horoscopo.Application.Interfaces;
using Horoscopo.Domain.Common;
using Horoscopo.Domain.Interfaces;

namespace Horoscopo.Application.Commands;

public record LoginCommand(string Email, string Password) : IRequest<Result<TokenDto>>;

public sealed class LoginCommandHandler : IHandler<LoginCommand, Result<TokenDto>>
{
    private readonly IUserRepository _userRepo;
    private readonly IAuthService _authService;

    public LoginCommandHandler(IUserRepository userRepo, IAuthService authService)
    {
        _userRepo = userRepo;
        _authService = authService;
    }

    public async Task<Result<TokenDto>> HandleAsync(LoginCommand request, CancellationToken ct = default)
    {
        var passwordResult = await _authService.CheckPasswordAsync(request.Email, request.Password, ct);
        if (!passwordResult.IsSuccess)
            return Result<TokenDto>.Failure("Invalid email or password.");

        var user = await _userRepo.GetByEmailAsync(request.Email.Trim().ToLowerInvariant(), ct);
        if (user is null)
            return Result<TokenDto>.Failure("Invalid email or password.");

        var token = await _authService.GenerateTokenAsync(user, ct);
        return Result<TokenDto>.Success(token);
    }
}
