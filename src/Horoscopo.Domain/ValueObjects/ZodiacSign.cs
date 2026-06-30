namespace Horoscopo.Domain.ValueObjects;

public enum ZodiacSignType
{
    Aries, Taurus, Gemini, Cancer, Leo, Virgo,
    Libra, Scorpio, Sagittarius, Capricorn, Aquarius, Pisces
}

public sealed record ZodiacSign
{
    public ZodiacSignType Value { get; }

    private ZodiacSign(ZodiacSignType value) => Value = value;

    public string DisplayName => Value.ToString();

    // External API expects capitalized English: "Aries", "Libra", etc.
    public string ToApiString() => Value.ToString();

    public static ZodiacSign FromBirthDate(DateOnly date)
    {
        var type = (date.Month, date.Day) switch
        {
            (3, >= 21) => ZodiacSignType.Aries,
            (4, <= 19) => ZodiacSignType.Aries,
            (4, _)     => ZodiacSignType.Taurus,
            (5, <= 20) => ZodiacSignType.Taurus,
            (5, _)     => ZodiacSignType.Gemini,
            (6, <= 20) => ZodiacSignType.Gemini,
            (6, _)     => ZodiacSignType.Cancer,
            (7, <= 22) => ZodiacSignType.Cancer,
            (7, _)     => ZodiacSignType.Leo,
            (8, <= 22) => ZodiacSignType.Leo,
            (8, _)     => ZodiacSignType.Virgo,
            (9, <= 22) => ZodiacSignType.Virgo,
            (9, _)     => ZodiacSignType.Libra,
            (10, <= 22) => ZodiacSignType.Libra,
            (10, _)    => ZodiacSignType.Scorpio,
            (11, <= 21) => ZodiacSignType.Scorpio,
            (11, _)    => ZodiacSignType.Sagittarius,
            (12, <= 21) => ZodiacSignType.Sagittarius,
            (12, _)    => ZodiacSignType.Capricorn,
            (1, <= 19) => ZodiacSignType.Capricorn,
            (1, _)     => ZodiacSignType.Aquarius,
            (2, <= 18) => ZodiacSignType.Aquarius,
            _          => ZodiacSignType.Pisces
        };

        return new ZodiacSign(type);
    }
}
