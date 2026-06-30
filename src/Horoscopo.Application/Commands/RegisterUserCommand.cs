using Horoscopo.Application.Dispatcher;
using Horoscopo.Application.DTOs;
using Horoscopo.Application.Interfaces;
using Horoscopo.Application.Mappings;
using Horoscopo.Domain.Common;
using Horoscopo.Domain.Entities;
using Horoscopo.Domain.Interfaces;
using Horoscopo.Domain.ValueObjects;

namespace Horoscopo.Application.Commands;

public record RegisterUserCommand(
    string Username,
    string Email,
    string BirthDate,
    string Password) : IRequest<Result<UserDto>>;

public sealed class RegisterUserCommandHandler : IHandler<RegisterUserCommand, Result<UserDto>>
{
    private readonly IUserRepository _userRepo;
    private readonly IAuthService _authService;

    public RegisterUserCommandHandler(IUserRepository userRepo, IAuthService authService)
    {
        _userRepo = userRepo;
        _authService = authService;
    }

    public async Task<Result<UserDto>> HandleAsync(RegisterUserCommand request, CancellationToken ct = default)
    {
        var usernameResult = Username.Create(request.Username);
        if (!usernameResult.IsSuccess) return Result<UserDto>.Failure(usernameResult.Error!);

        var emailResult = Email.Create(request.Email);
        if (!emailResult.IsSuccess) return Result<UserDto>.Failure(emailResult.Error!);

        if (!DateOnly.TryParse(request.BirthDate, out var parsedDate))
            return Result<UserDto>.Failure("Invalid birth date format. Use yyyy-MM-dd.");

        var birthDateResult = BirthDate.Create(parsedDate);
        if (!birthDateResult.IsSuccess) return Result<UserDto>.Failure(birthDateResult.Error!);

        if (await _userRepo.ExistsByEmailAsync(emailResult.Value!.Value, ct))
            return Result<UserDto>.Failure("Email is already registered.");

        if (await _userRepo.ExistsByUsernameAsync(usernameResult.Value!.Value, ct))
            return Result<UserDto>.Failure("Username is already taken.");

        var userResult = User.Create(usernameResult.Value!, emailResult.Value!, birthDateResult.Value!);
        if (!userResult.IsSuccess) return Result<UserDto>.Failure(userResult.Error!);

        var createResult = await _authService.CreateUserAsync(userResult.Value!, request.Password, ct);
        if (!createResult.IsSuccess) return Result<UserDto>.Failure(createResult.Error!);

        return Result<UserDto>.Success(userResult.Value!.ToDto());
    }
}
