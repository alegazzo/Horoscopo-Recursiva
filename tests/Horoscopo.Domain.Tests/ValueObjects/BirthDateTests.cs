using Horoscopo.Domain.ValueObjects;
using Shouldly;

namespace Horoscopo.Domain.Tests.ValueObjects;

public class BirthDateTests
{
    [Fact]
    public void Create_WithValidDate_ShouldSucceed()
    {
        var date = new DateOnly(1990, 6, 15);
        var result = BirthDate.Create(date);
        result.IsSuccess.ShouldBeTrue();
        result.Value!.Value.ShouldBe(date);
    }

    [Fact]
    public void Create_WithFutureDate_ShouldFail()
    {
        var future = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1));
        var result = BirthDate.Create(future);
        result.IsSuccess.ShouldBeFalse();
    }

    [Fact]
    public void Create_WithTodayDate_ShouldFail()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var result = BirthDate.Create(today);
        result.IsSuccess.ShouldBeFalse();
    }

    [Fact]
    public void Create_WithAgeLessThan13_ShouldFail()
    {
        var tooYoung = DateOnly.FromDateTime(DateTime.UtcNow.AddYears(-10));
        var result = BirthDate.Create(tooYoung);
        result.IsSuccess.ShouldBeFalse();
    }

    [Fact]
    public void Create_WithAgeOver120_ShouldFail()
    {
        var tooOld = new DateOnly(1850, 1, 1);
        var result = BirthDate.Create(tooOld);
        result.IsSuccess.ShouldBeFalse();
    }

    [Fact]
    public void Create_WithExactly13Years_ShouldSucceed()
    {
        var exactly13 = DateOnly.FromDateTime(DateTime.UtcNow.AddYears(-13).AddDays(-1));
        var result = BirthDate.Create(exactly13);
        result.IsSuccess.ShouldBeTrue();
    }
}
