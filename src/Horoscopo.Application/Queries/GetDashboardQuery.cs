using Horoscopo.Application.Dispatcher;
using Horoscopo.Application.DTOs;
using Horoscopo.Application.Interfaces;
using Horoscopo.Domain.Common;
using Horoscopo.Domain.Interfaces;

namespace Horoscopo.Application.Queries;

public record GetDashboardQuery(Guid UserId) : IRequest<Result<DashboardDto>>;

public sealed class GetDashboardQueryHandler : IHandler<GetDashboardQuery, Result<DashboardDto>>
{
    private readonly IUserRepository _userRepo;
    private readonly IHoroscopeService _horoscopeService;

    public GetDashboardQueryHandler(IUserRepository userRepo, IHoroscopeService horoscopeService)
    {
        _userRepo = userRepo;
        _horoscopeService = horoscopeService;
    }

    public async Task<Result<DashboardDto>> HandleAsync(GetDashboardQuery request, CancellationToken ct = default)
    {
        var user = await _userRepo.GetByIdAsync(request.UserId, ct);
        if (user is null) return Result<DashboardDto>.Failure("User not found.");

        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var horoscopeResult = await _horoscopeService.GetOrFetchAsync(
            user.ZodiacSign.ToApiString(), today, "es", ct);

        if (!horoscopeResult.IsSuccess)
            return Result<DashboardDto>.Failure(horoscopeResult.Error!);

        return Result<DashboardDto>.Success(new DashboardDto(
            user.Username.Value,
            user.ZodiacSign.DisplayName,
            user.DaysUntilBirthday(today),
            horoscopeResult.Value!,
            today.ToString("yyyy-MM-dd")));
    }
}
