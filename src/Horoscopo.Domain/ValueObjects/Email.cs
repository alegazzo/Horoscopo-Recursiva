using System.Text.RegularExpressions;
using Horoscopo.Domain.Common;

namespace Horoscopo.Domain.ValueObjects;

public sealed record Email
{
    private static readonly Regex ValidPattern =
        new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled | RegexOptions.IgnoreCase);

    public string Value { get; }

    private Email(string value) => Value = value;

    public static Result<Email> Create(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return Result<Email>.Failure("Email cannot be empty.");

        var trimmed = value.Trim();
        if (!ValidPattern.IsMatch(trimmed))
            return Result<Email>.Failure("Email format is invalid.");

        return Result<Email>.Success(new Email(trimmed.ToLowerInvariant()));
    }

    public override string ToString() => Value;
}
