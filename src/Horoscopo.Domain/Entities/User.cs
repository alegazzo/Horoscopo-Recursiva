using Horoscopo.Domain.Common;
using Horoscopo.Domain.ValueObjects;

namespace Horoscopo.Domain.Entities;

public sealed class User
{
    public Guid Id { get; private set; }
    public Username Username { get; private set; } = null!;
    public Email Email { get; private set; } = null!;
    public BirthDate BirthDate { get; private set; } = null!;
    public ZodiacSign ZodiacSign { get; private set; } = null!;
    public DateTime CreatedAt { get; private set; }

    private User() { }

    public static Result<User> Create(Username username, Email email, BirthDate birthDate)
    {
        var user = new User
        {
            Id = Guid.NewGuid(),
            Username = username,
            Email = email,
            BirthDate = birthDate,
            ZodiacSign = ZodiacSign.FromBirthDate(birthDate.Value),
            CreatedAt = DateTime.UtcNow
        };
        return Result<User>.Success(user);
    }

    // Used by the repository to reconstruct an existing user from persistence — skips validation.
    public static User Reconstitute(Guid id, Username username, Email email, BirthDate birthDate, DateTime createdAt)
    {
        return new User
        {
            Id = id,
            Username = username,
            Email = email,
            BirthDate = birthDate,
            ZodiacSign = ZodiacSign.FromBirthDate(birthDate.Value),
            CreatedAt = createdAt
        };
    }

    public Result UpdateProfile(Email email, BirthDate birthDate)
    {
        Email = email;
        BirthDate = birthDate;
        ZodiacSign = ZodiacSign.FromBirthDate(birthDate.Value);
        return Result.Success();
    }

    // Returns 0 if today is the birthday, otherwise days until next occurrence.
    public int DaysUntilBirthday(DateOnly today)
    {
        var thisYear = new DateOnly(today.Year, BirthDate.Value.Month, BirthDate.Value.Day);

        if (thisYear == today) return 0;

        if (thisYear < today)
            thisYear = new DateOnly(today.Year + 1, BirthDate.Value.Month, BirthDate.Value.Day);

        return thisYear.DayNumber - today.DayNumber;
    }
}
