using Horoscopo.Domain.ValueObjects;
using Shouldly;

namespace Horoscopo.Domain.Tests.ValueObjects;

public class ZodiacSignTests
{
    [Theory]
    [InlineData(3, 21, ZodiacSignType.Aries)]
    [InlineData(4, 19, ZodiacSignType.Aries)]
    [InlineData(4, 20, ZodiacSignType.Taurus)]
    [InlineData(5, 20, ZodiacSignType.Taurus)]
    [InlineData(5, 21, ZodiacSignType.Gemini)]
    [InlineData(6, 20, ZodiacSignType.Gemini)]
    [InlineData(6, 21, ZodiacSignType.Cancer)]
    [InlineData(7, 22, ZodiacSignType.Cancer)]
    [InlineData(7, 23, ZodiacSignType.Leo)]
    [InlineData(8, 22, ZodiacSignType.Leo)]
    [InlineData(8, 23, ZodiacSignType.Virgo)]
    [InlineData(9, 22, ZodiacSignType.Virgo)]
    [InlineData(9, 23, ZodiacSignType.Libra)]
    [InlineData(10, 22, ZodiacSignType.Libra)]
    [InlineData(10, 23, ZodiacSignType.Scorpio)]
    [InlineData(11, 21, ZodiacSignType.Scorpio)]
    [InlineData(11, 22, ZodiacSignType.Sagittarius)]
    [InlineData(12, 21, ZodiacSignType.Sagittarius)]
    [InlineData(12, 22, ZodiacSignType.Capricorn)]
    [InlineData(1, 19, ZodiacSignType.Capricorn)]
    [InlineData(1, 20, ZodiacSignType.Aquarius)]
    [InlineData(2, 18, ZodiacSignType.Aquarius)]
    [InlineData(2, 19, ZodiacSignType.Pisces)]
    [InlineData(3, 20, ZodiacSignType.Pisces)]
    public void FromBirthDate_ShouldReturnCorrectSign(int month, int day, ZodiacSignType expected)
    {
        var date = new DateOnly(2000, month, day);
        var sign = ZodiacSign.FromBirthDate(date);
        sign.Value.ShouldBe(expected);
    }

    [Fact]
    public void ToApiString_ShouldReturnCapitalizedEnglishName()
    {
        var sign = ZodiacSign.FromBirthDate(new DateOnly(1990, 9, 25));
        sign.ToApiString().ShouldBe("Libra");
    }

    [Fact]
    public void DisplayName_ShouldMatchToApiString()
    {
        var sign = ZodiacSign.FromBirthDate(new DateOnly(1985, 3, 1));
        sign.DisplayName.ShouldBe(sign.ToApiString());
    }
}
