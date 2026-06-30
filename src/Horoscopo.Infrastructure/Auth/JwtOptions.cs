namespace Horoscopo.Infrastructure.Auth;

public sealed record JwtOptions
{
    public const string SectionName = "JwtOptions";

    public string Secret { get; init; } = string.Empty;
    public string Issuer { get; init; } = string.Empty;
    public string Audience { get; init; } = string.Empty;
    public int ExpiryHours { get; init; } = 1;
}
