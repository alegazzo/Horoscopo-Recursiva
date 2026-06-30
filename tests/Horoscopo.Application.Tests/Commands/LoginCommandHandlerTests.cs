using Horoscopo.Application.Commands;
using Horoscopo.Application.DTOs;
using Horoscopo.Application.Interfaces;
using Horoscopo.Domain.Common;
using Horoscopo.Domain.Entities;
using Horoscopo.Domain.Interfaces;
using Horoscopo.Domain.ValueObjects;
using NSubstitute;
using Shouldly;

namespace Horoscopo.Application.Tests.Commands;

public class LoginCommandHandlerTests
{
    private readonly IUserRepository _userRepo = Substitute.For<IUserRepository>();
    private readonly IAuthService _authService = Substitute.For<IAuthService>();
    private readonly LoginCommandHandler _handler;

    public LoginCommandHandlerTests()
    {
        _handler = new LoginCommandHandler(_userRepo, _authService);
    }

    private static User BuildUser()
    {
        var username = Username.Create("johndoe").Value!;
        var email = Email.Create("john@example.com").Value!;
        var bd = BirthDate.Create(new DateOnly(1990, 6, 15)).Value!;
        return User.Create(username, email, bd).Value!;
    }

    [Fact]
    public async Task HandleAsync_WithValidCredentials_ShouldReturnToken()
    {
        var user = BuildUser();
        var expectedToken = new TokenDto("jwt-token", DateTime.UtcNow.AddHours(1), null!);

        _authService.CheckPasswordAsync("john@example.com", "P@ssword1!").Returns(Result.Success());
        _userRepo.GetByEmailAsync("john@example.com").Returns(user);
        _authService.GenerateTokenAsync(user).Returns(expectedToken);

        var result = await _handler.HandleAsync(new LoginCommand("john@example.com", "P@ssword1!"));

        result.IsSuccess.ShouldBeTrue();
        result.Value!.AccessToken.ShouldBe("jwt-token");
    }

    [Fact]
    public async Task HandleAsync_WithWrongPassword_ShouldFail()
    {
        _authService.CheckPasswordAsync(Arg.Any<string>(), Arg.Any<string>())
            .Returns(Result.Failure("Invalid credentials."));

        var result = await _handler.HandleAsync(new LoginCommand("john@example.com", "wrong"));

        result.IsSuccess.ShouldBeFalse();
        await _userRepo.DidNotReceive().GetByEmailAsync(Arg.Any<string>());
    }

    [Fact]
    public async Task HandleAsync_WhenUserNotFound_ShouldFail()
    {
        _authService.CheckPasswordAsync(Arg.Any<string>(), Arg.Any<string>()).Returns(Result.Success());
        _userRepo.GetByEmailAsync(Arg.Any<string>()).Returns((User?)null);

        var result = await _handler.HandleAsync(new LoginCommand("ghost@example.com", "pass"));

        result.IsSuccess.ShouldBeFalse();
    }
}
