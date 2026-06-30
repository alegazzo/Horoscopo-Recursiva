using Horoscopo.Domain.ValueObjects;
using Shouldly;

namespace Horoscopo.Domain.Tests.ValueObjects;

public class EmailTests
{
    [Theory]
    [InlineData("user@example.com")]
    [InlineData("USER@EXAMPLE.COM")]
    [InlineData("user.name+tag@sub.domain.org")]
    public void Create_WithValidEmail_ShouldSucceed(string email)
    {
        var result = Email.Create(email);
        result.IsSuccess.ShouldBeTrue();
        result.Value!.Value.ShouldBe(email.Trim().ToLowerInvariant());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void Create_WithEmptyValue_ShouldFail(string? value)
    {
        var result = Email.Create(value);
        result.IsSuccess.ShouldBeFalse();
    }

    [Theory]
    [InlineData("notanemail")]
    [InlineData("missing@dot")]
    [InlineData("@nodomain.com")]
    [InlineData("spaces in@email.com")]
    public void Create_WithInvalidFormat_ShouldFail(string value)
    {
        var result = Email.Create(value);
        result.IsSuccess.ShouldBeFalse();
    }

    [Fact]
    public void Create_ShouldNormalizeToLowercase()
    {
        var result = Email.Create("User@Example.COM");
        result.IsSuccess.ShouldBeTrue();
        result.Value!.Value.ShouldBe("user@example.com");
    }
}
