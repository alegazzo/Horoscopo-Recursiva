namespace Horoscopo.Domain.Entities;

public sealed class HoroscopeCache
{
    public Guid Id { get; private set; }
    public string Sign { get; private set; } = string.Empty;
    public DateOnly Date { get; private set; }
    public string Lang { get; private set; } = string.Empty;
    public string Content { get; private set; } = string.Empty;
    public DateTime CreatedAt { get; private set; }

    private HoroscopeCache() { }

    public static HoroscopeCache Create(string sign, DateOnly date, string lang, string content) =>
        new()
        {
            Id = Guid.NewGuid(),
            Sign = sign,
            Date = date,
            Lang = lang,
            Content = content,
            CreatedAt = DateTime.UtcNow
        };
}
