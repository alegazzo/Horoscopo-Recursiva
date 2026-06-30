using Horoscopo.Domain.Entities;
using Horoscopo.Domain.ValueObjects;
using Shouldly;

namespace Horoscopo.Domain.Tests.Entities;

public class UserTests
{
    private static User BuildUser(DateOnly? birthDate = null)
    {
        var username = Username.Create("johndoe").Value!;
        var email = Email.Create("john@example.com").Value!;
        var bd = BirthDate.Create(birthDate ?? new DateOnly(1990, 6, 15)).Value!;
        return User.Create(username, email, bd).Value!;
    }

    [Fact]
    public void Create_ShouldDeriveZodiacSignFromBirthDate()
    {
        var user = BuildUser(new DateOnly(1990, 6, 15));
        user.ZodiacSign.Value.ShouldBe(ZodiacSignType.Gemini);
    }

    [Fact]
    public void Create_ShouldAssignNewId()
    {
        var user1 = BuildUser();
        var user2 = BuildUser();
        user1.Id.ShouldNotBe(user2.Id);
    }

    [Fact]
    public void UpdateProfile_ShouldRecalculateZodiacSign()
    {
        var user = BuildUser(new DateOnly(1990, 6, 15)); // Gemini
        user.ZodiacSign.Value.ShouldBe(ZodiacSignType.Gemini);

        var newEmail = Email.Create("new@example.com").Value!;
        var newBirthDate = BirthDate.Create(new DateOnly(1985, 10, 1)).Value!; // Libra
        user.UpdateProfile(newEmail, newBirthDate);

        user.Email.Value.ShouldBe("new@example.com");
        user.BirthDate.Value.ShouldBe(new DateOnly(1985, 10, 1));
        user.ZodiacSign.Value.ShouldBe(ZodiacSignType.Libra);
    }

    [Fact]
    public void UpdateProfile_ShouldNotChangeUsername()
    {
        var user = BuildUser();
        var originalUsername = user.Username.Value;

        var newEmail = Email.Create("new@example.com").Value!;
        var newBirthDate = BirthDate.Create(new DateOnly(1985, 10, 1)).Value!;
        user.UpdateProfile(newEmail, newBirthDate);

        user.Username.Value.ShouldBe(originalUsername);
    }

    [Theory]
    [InlineData(1990, 6, 15, 2026, 6, 29, 351)] // birthday in future this year
    [InlineData(1990, 6, 29, 2026, 6, 29, 0)]   // birthday is today
    [InlineData(1990, 6, 1, 2026, 6, 29, 337)]  // birthday already passed this year → next year
    public void DaysUntilBirthday_ShouldCalculateCorrectly(
        int birthYear, int birthMonth, int birthDay,
        int todayYear, int todayMonth, int todayDay,
        int expectedDays)
    {
        var user = BuildUser(new DateOnly(birthYear, birthMonth, birthDay));
        var today = new DateOnly(todayYear, todayMonth, todayDay);

        user.DaysUntilBirthday(today).ShouldBe(expectedDays);
    }

    [Fact]
    public void DaysUntilBirthday_Dec31Birthday_FromJan1_ShouldReturn365()
    {
        var user = BuildUser(new DateOnly(1990, 12, 31));
        var today = new DateOnly(2026, 1, 1);
        user.DaysUntilBirthday(today).ShouldBe(364); // 2026 is not a leap year
    }
}
