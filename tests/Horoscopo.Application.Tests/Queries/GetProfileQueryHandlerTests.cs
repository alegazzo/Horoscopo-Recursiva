using Horoscopo.Application.Queries;
using Horoscopo.Domain.Entities;
using Horoscopo.Domain.Interfaces;
using Horoscopo.Domain.ValueObjects;
using NSubstitute;
using Shouldly;

namespace Horoscopo.Application.Tests.Queries;

public class GetProfileQueryHandlerTests
{
    private readonly IUserRepository _userRepo = Substitute.For<IUserRepository>();
    private readonly GetProfileQueryHandler _handler;

    public GetProfileQueryHandlerTests()
    {
        _handler = new GetProfileQueryHandler(_userRepo);
    }

    [Fact]
    public async Task HandleAsync_WithValidUser_ShouldReturnUserDto()
    {
        var username = Username.Create("johndoe").Value!;
        var email = Email.Create("john@example.com").Value!;
        var bd = BirthDate.Create(new DateOnly(1990, 6, 15)).Value!;
        var user = User.Create(username, email, bd).Value!;

        _userRepo.GetByIdAsync(user.Id).Returns(user);

        var result = await _handler.HandleAsync(new GetProfileQuery(user.Id));

        result.IsSuccess.ShouldBeTrue();
        result.Value!.Username.ShouldBe("johndoe");
        result.Value.Email.ShouldBe("john@example.com");
        result.Value.BirthDate.ShouldBe("1990-06-15");
        result.Value.ZodiacSign.ShouldBe("Gemini");
    }

    [Fact]
    public async Task HandleAsync_WhenUserNotFound_ShouldFail()
    {
        _userRepo.GetByIdAsync(Arg.Any<Guid>()).Returns((User?)null);

        var result = await _handler.HandleAsync(new GetProfileQuery(Guid.NewGuid()));

        result.IsSuccess.ShouldBeFalse();
        result.Error!.ShouldContain("not found");
    }
}
