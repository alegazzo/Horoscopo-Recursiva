using Horoscopo.Application.Interfaces;
using Horoscopo.Application.Queries;
using Horoscopo.Domain.Common;
using Horoscopo.Domain.Entities;
using Horoscopo.Domain.Interfaces;
using Horoscopo.Domain.ValueObjects;
using NSubstitute;
using Shouldly;

namespace Horoscopo.Application.Tests.Queries;

public class GetDashboardQueryHandlerTests
{
    private readonly IUserRepository _userRepo = Substitute.For<IUserRepository>();
    private readonly IHoroscopeService _horoscopeService = Substitute.For<IHoroscopeService>();
    private readonly GetDashboardQueryHandler _handler;

    public GetDashboardQueryHandlerTests()
    {
        _handler = new GetDashboardQueryHandler(_userRepo, _horoscopeService);
    }

    private static User BuildUser(DateOnly birthDate)
    {
        var username = Username.Create("johndoe").Value!;
        var email = Email.Create("john@example.com").Value!;
        var bd = BirthDate.Create(birthDate).Value!;
        return User.Create(username, email, bd).Value!;
    }

    [Fact]
    public async Task HandleAsync_WithValidUser_ShouldReturnDashboard()
    {
        var user = BuildUser(new DateOnly(1990, 6, 15));
        _userRepo.GetByIdAsync(user.Id).Returns(user);
        _horoscopeService.GetOrFetchAsync(Arg.Any<string>(), Arg.Any<DateOnly>(), Arg.Any<string>())
            .Returns(Result<string>.Success("Hoy es un buen día para Géminis."));

        var result = await _handler.HandleAsync(new GetDashboardQuery(user.Id));

        result.IsSuccess.ShouldBeTrue();
        result.Value!.Username.ShouldBe("johndoe");
        result.Value.ZodiacSign.ShouldBe("Gemini");
        result.Value.Horoscope.ShouldBe("Hoy es un buen día para Géminis.");
        result.Value.DaysUntilBirthday.ShouldBeGreaterThanOrEqualTo(0);
    }

    [Fact]
    public async Task HandleAsync_WhenUserNotFound_ShouldFail()
    {
        _userRepo.GetByIdAsync(Arg.Any<Guid>()).Returns((User?)null);

        var result = await _handler.HandleAsync(new GetDashboardQuery(Guid.NewGuid()));

        result.IsSuccess.ShouldBeFalse();
        await _horoscopeService.DidNotReceive()
            .GetOrFetchAsync(Arg.Any<string>(), Arg.Any<DateOnly>(), Arg.Any<string>());
    }

    [Fact]
    public async Task HandleAsync_WhenHoroscopeServiceFails_ShouldFail()
    {
        var user = BuildUser(new DateOnly(1990, 6, 15));
        _userRepo.GetByIdAsync(user.Id).Returns(user);
        _horoscopeService.GetOrFetchAsync(Arg.Any<string>(), Arg.Any<DateOnly>(), Arg.Any<string>())
            .Returns(Result<string>.Failure("External API unavailable."));

        var result = await _handler.HandleAsync(new GetDashboardQuery(user.Id));

        result.IsSuccess.ShouldBeFalse();
        result.Error!.ShouldContain("unavailable");
    }

    [Fact]
    public async Task HandleAsync_ShouldPassCorrectSignToHoroscopeService()
    {
        var user = BuildUser(new DateOnly(1990, 9, 25)); // Libra
        _userRepo.GetByIdAsync(user.Id).Returns(user);
        _horoscopeService.GetOrFetchAsync(Arg.Any<string>(), Arg.Any<DateOnly>(), Arg.Any<string>())
            .Returns(Result<string>.Success("Horoscopo Libra."));

        await _handler.HandleAsync(new GetDashboardQuery(user.Id));

        await _horoscopeService.Received(1)
            .GetOrFetchAsync("Libra", Arg.Any<DateOnly>(), "es");
    }
}
