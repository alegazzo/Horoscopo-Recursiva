using Horoscopo.Domain.Common;

namespace Horoscopo.Domain.ValueObjects;

public sealed record BirthDate
{
    public DateOnly Value { get; }

    private BirthDate(DateOnly value) => Value = value;

    public static Result<BirthDate> Create(DateOnly value)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        if (value >= today)
            return Result<BirthDate>.Failure("Birth date must be in the past.");

        var age = today.Year - value.Year;
        if (value > today.AddYears(-age)) age--;

        if (age < 13)
            return Result<BirthDate>.Failure("User must be at least 13 years old.");

        if (age > 120)
            return Result<BirthDate>.Failure("Birth date is not valid.");

        return Result<BirthDate>.Success(new BirthDate(value));
    }
}
