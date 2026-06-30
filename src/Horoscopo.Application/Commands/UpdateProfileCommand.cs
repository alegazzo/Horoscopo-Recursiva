using Horoscopo.Application.Dispatcher;
using Horoscopo.Application.DTOs;
using Horoscopo.Application.Interfaces;
using Horoscopo.Application.Mappings;
using Horoscopo.Domain.Common;
using Horoscopo.Domain.Interfaces;
using Horoscopo.Domain.ValueObjects;

namespace Horoscopo.Application.Commands;

public record UpdateProfileCommand(
    Guid UserId,
    string Email,
    string BirthDate,
    string? CurrentPassword,
    string? NewPassword) : IRequest<Result<UserDto>>;

public sealed class UpdateProfileCommandHandler : IHandler<UpdateProfileCommand, Result<UserDto>>
{
    private readonly IUserRepository _userRepo;
    private readonly IAuthService _authService;

    public UpdateProfileCommandHandler(IUserRepository userRepo, IAuthService authService)
    {
        _userRepo = userRepo;
        _authService = authService;
    }

    public async Task<Result<UserDto>> HandleAsync(UpdateProfileCommand request, CancellationToken ct = default)
    {
        var user = await _userRepo.GetByIdAsync(request.UserId, ct);
        if (user is null) return Result<UserDto>.Failure("User not found.");

        var emailResult = Email.Create(request.Email);
        if (!emailResult.IsSuccess) return Result<UserDto>.Failure(emailResult.Error!);

        if (emailResult.Value!.Value != user.Email.Value &&
            await _userRepo.ExistsByEmailAsync(emailResult.Value.Value, ct))
            return Result<UserDto>.Failure("Email is already in use.");

        if (!DateOnly.TryParse(request.BirthDate, out var parsedDate))
            return Result<UserDto>.Failure("Invalid birth date format. Use yyyy-MM-dd.");

        var birthDateResult = BirthDate.Create(parsedDate);
        if (!birthDateResult.IsSuccess) return Result<UserDto>.Failure(birthDateResult.Error!);

        if (!string.IsNullOrWhiteSpace(request.NewPassword))
        {
            if (string.IsNullOrWhiteSpace(request.CurrentPassword))
                return Result<UserDto>.Failure("Current password is required to set a new password.");

            var pwResult = await _authService.UpdatePasswordAsync(
                request.UserId, request.CurrentPassword, request.NewPassword, ct);
            if (!pwResult.IsSuccess) return Result<UserDto>.Failure(pwResult.Error!);
        }

        // Username is intentionally not updated — immutable by design (spec §RF-7, ADR 0001)
        user.UpdateProfile(emailResult.Value!, birthDateResult.Value!);
        await _userRepo.UpdateAsync(user, ct);

        return Result<UserDto>.Success(user.ToDto());
    }
}
