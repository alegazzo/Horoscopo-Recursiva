using Horoscopo.Application.Commands;
using Horoscopo.Application.Interfaces;
using Horoscopo.Domain.Common;
using Horoscopo.Domain.Entities;
using Horoscopo.Domain.Interfaces;
using Horoscopo.Domain.ValueObjects;
using NSubstitute;
using Shouldly;

namespace Horoscopo.Application.Tests.Commands;

public class UpdateProfileCommandHandlerTests
{
    private readonly IUserRepository _userRepo = Substitute.For<IUserRepository>();
    private readonly IAuthService _authService = Substitute.For<IAuthService>();
    private readonly UpdateProfileCommandHandler _handler;

    public UpdateProfileCommandHandlerTests()
    {
        _handler = new UpdateProfileCommandHandler(_userRepo, _authService);
    }

    private static User BuildUser()
    {
        var username = Username.Create("johndoe").Value!;
        var email = Email.Create("john@example.com").Value!;
        var bd = BirthDate.Create(new DateOnly(1990, 6, 15)).Value!;
        return User.Create(username, email, bd).Value!;
    }

    [Fact]
    public async Task HandleAsync_WithValidData_ShouldUpdateEmailAndBirthDate()
    {
        var user = BuildUser();
        _userRepo.GetByIdAsync(user.Id).Returns(user);
        _userRepo.ExistsByEmailAsync("new@example.com").Returns(false);

        var cmd = new UpdateProfileCommand(user.Id, "new@example.com", "1985-10-01", null, null);
        var result = await _handler.HandleAsync(cmd);

        result.IsSuccess.ShouldBeTrue();
        result.Value!.Email.ShouldBe("new@example.com");
        result.Value.BirthDate.ShouldBe("1985-10-01");
        result.Value.ZodiacSign.ShouldBe("Libra");
    }

    [Fact]
    public async Task HandleAsync_ShouldNeverUpdateUsername()
    {
        var user = BuildUser();
        _userRepo.GetByIdAsync(user.Id).Returns(user);
        _userRepo.ExistsByEmailAsync(Arg.Any<string>()).Returns(false);

        var originalUsername = user.Username.Value;
        var cmd = new UpdateProfileCommand(user.Id, "new@example.com", "1985-10-01", null, null);
        await _handler.HandleAsync(cmd);

        user.Username.Value.ShouldBe(originalUsername);
    }

    [Fact]
    public async Task HandleAsync_WhenUserNotFound_ShouldFail()
    {
        _userRepo.GetByIdAsync(Arg.Any<Guid>()).Returns((User?)null);

        var result = await _handler.HandleAsync(
            new UpdateProfileCommand(Guid.NewGuid(), "e@e.com", "1990-01-01", null, null));

        result.IsSuccess.ShouldBeFalse();
        result.Error!.ShouldContain("not found");
    }

    [Fact]
    public async Task HandleAsync_WithDuplicateEmail_ShouldFail()
    {
        var user = BuildUser();
        _userRepo.GetByIdAsync(user.Id).Returns(user);
        _userRepo.ExistsByEmailAsync("taken@example.com").Returns(true);

        var cmd = new UpdateProfileCommand(user.Id, "taken@example.com", "1985-10-01", null, null);
        var result = await _handler.HandleAsync(cmd);

        result.IsSuccess.ShouldBeFalse();
        await _userRepo.DidNotReceive().UpdateAsync(Arg.Any<User>());
    }

    [Fact]
    public async Task HandleAsync_WithNewPasswordButNoCurrentPassword_ShouldFail()
    {
        var user = BuildUser();
        _userRepo.GetByIdAsync(user.Id).Returns(user);
        _userRepo.ExistsByEmailAsync(Arg.Any<string>()).Returns(false);

        var cmd = new UpdateProfileCommand(user.Id, "john@example.com", "1990-06-15", null, "NewPass1!");
        var result = await _handler.HandleAsync(cmd);

        result.IsSuccess.ShouldBeFalse();
        result.Error!.ShouldContain("Current password");
    }
}
