using Horoscopo.Application.Commands;
using Horoscopo.Application.Interfaces;
using Horoscopo.Domain.Common;
using Horoscopo.Domain.Entities;
using Horoscopo.Domain.Interfaces;
using NSubstitute;
using Shouldly;

namespace Horoscopo.Application.Tests.Commands;

public class RegisterUserCommandHandlerTests
{
    private readonly IUserRepository _userRepo = Substitute.For<IUserRepository>();
    private readonly IAuthService _authService = Substitute.For<IAuthService>();
    private readonly RegisterUserCommandHandler _handler;

    public RegisterUserCommandHandlerTests()
    {
        _handler = new RegisterUserCommandHandler(_userRepo, _authService);
    }

    private static RegisterUserCommand ValidCommand() => new(
        "johndoe", "john@example.com", "1990-06-15", "P@ssword1!");

    [Fact]
    public async Task HandleAsync_WithValidData_ShouldReturnUserDto()
    {
        _userRepo.ExistsByEmailAsync(Arg.Any<string>()).Returns(false);
        _userRepo.ExistsByUsernameAsync(Arg.Any<string>()).Returns(false);
        _authService.CreateUserAsync(Arg.Any<User>(), Arg.Any<string>())
            .Returns(Result<Guid>.Success(Guid.NewGuid()));

        var result = await _handler.HandleAsync(ValidCommand());

        result.IsSuccess.ShouldBeTrue();
        result.Value!.Username.ShouldBe("johndoe");
        result.Value.Email.ShouldBe("john@example.com");
        result.Value.ZodiacSign.ShouldBe("Gemini");
    }

    [Fact]
    public async Task HandleAsync_WithDuplicateEmail_ShouldFail()
    {
        _userRepo.ExistsByEmailAsync(Arg.Any<string>()).Returns(true);

        var result = await _handler.HandleAsync(ValidCommand());

        result.IsSuccess.ShouldBeFalse();
        result.Error!.ShouldContain("Email");
        await _authService.DidNotReceive().CreateUserAsync(Arg.Any<User>(), Arg.Any<string>());
    }

    [Fact]
    public async Task HandleAsync_WithDuplicateUsername_ShouldFail()
    {
        _userRepo.ExistsByEmailAsync(Arg.Any<string>()).Returns(false);
        _userRepo.ExistsByUsernameAsync(Arg.Any<string>()).Returns(true);

        var result = await _handler.HandleAsync(ValidCommand());

        result.IsSuccess.ShouldBeFalse();
        result.Error!.ShouldContain("Username");
        await _authService.DidNotReceive().CreateUserAsync(Arg.Any<User>(), Arg.Any<string>());
    }

    [Fact]
    public async Task HandleAsync_WithInvalidEmail_ShouldFail()
    {
        var cmd = ValidCommand() with { Email = "not-an-email" };

        var result = await _handler.HandleAsync(cmd);

        result.IsSuccess.ShouldBeFalse();
        await _userRepo.DidNotReceive().ExistsByEmailAsync(Arg.Any<string>());
    }

    [Fact]
    public async Task HandleAsync_WithInvalidBirthDate_ShouldFail()
    {
        var cmd = ValidCommand() with { BirthDate = "not-a-date" };

        var result = await _handler.HandleAsync(cmd);

        result.IsSuccess.ShouldBeFalse();
    }

    [Fact]
    public async Task HandleAsync_WhenAuthServiceFails_ShouldFail()
    {
        _userRepo.ExistsByEmailAsync(Arg.Any<string>()).Returns(false);
        _userRepo.ExistsByUsernameAsync(Arg.Any<string>()).Returns(false);
        _authService.CreateUserAsync(Arg.Any<User>(), Arg.Any<string>())
            .Returns(Result<Guid>.Failure("Password too weak."));

        var result = await _handler.HandleAsync(ValidCommand());

        result.IsSuccess.ShouldBeFalse();
        result.Error!.ShouldContain("Password");
    }
}
