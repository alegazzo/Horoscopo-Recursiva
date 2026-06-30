using Horoscopo.Domain.ValueObjects;
using Shouldly;

namespace Horoscopo.Domain.Tests.ValueObjects;

public class UsernameTests
{
    [Theory]
    [InlineData("johndoe")]
    [InlineData("john_doe")]
    [InlineData("JohnDoe123")]
    [InlineData("abc")]
    public void Create_WithValidValue_ShouldSucceed(string value)
    {
        var result = Username.Create(value);
        result.IsSuccess.ShouldBeTrue();
        result.Value!.Value.ShouldBe(value);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void Create_WithEmptyValue_ShouldFail(string? value)
    {
        var result = Username.Create(value);
        result.IsSuccess.ShouldBeFalse();
        result.Error.ShouldNotBeNullOrEmpty();
    }

    [Theory]
    [InlineData("ab")]           // too short
    [InlineData("a")]
    public void Create_TooShort_ShouldFail(string value)
    {
        var result = Username.Create(value);
        result.IsSuccess.ShouldBeFalse();
    }

    [Fact]
    public void Create_TooLong_ShouldFail()
    {
        var value = new string('a', 51);
        var result = Username.Create(value);
        result.IsSuccess.ShouldBeFalse();
    }

    [Theory]
    [InlineData("john doe")]     // space
    [InlineData("john-doe")]     // hyphen
    [InlineData("john@doe")]     // @
    public void Create_WithInvalidChars_ShouldFail(string value)
    {
        var result = Username.Create(value);
        result.IsSuccess.ShouldBeFalse();
    }
}
