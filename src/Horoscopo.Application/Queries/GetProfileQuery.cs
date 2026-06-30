using Horoscopo.Application.Dispatcher;
using Horoscopo.Application.DTOs;
using Horoscopo.Application.Mappings;
using Horoscopo.Domain.Common;
using Horoscopo.Domain.Interfaces;

namespace Horoscopo.Application.Queries;

public record GetProfileQuery(Guid UserId) : IRequest<Result<UserDto>>;

public sealed class GetProfileQueryHandler : IHandler<GetProfileQuery, Result<UserDto>>
{
    private readonly IUserRepository _userRepo;

    public GetProfileQueryHandler(IUserRepository userRepo) => _userRepo = userRepo;

    public async Task<Result<UserDto>> HandleAsync(GetProfileQuery request, CancellationToken ct = default)
    {
        var user = await _userRepo.GetByIdAsync(request.UserId, ct);
        if (user is null) return Result<UserDto>.Failure("User not found.");
        return Result<UserDto>.Success(user.ToDto());
    }
}
