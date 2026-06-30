using System.Text.RegularExpressions;
using Horoscopo.Domain.Common;

namespace Horoscopo.Domain.ValueObjects;

public sealed record Username
{
    private static readonly Regex ValidPattern =
        new(@"^[a-zA-Z0-9_]{3,50}$", RegexOptions.Compiled);

    public string Value { get; }

    private Username(string value) => Value = value;

    public static Result<Username> Create(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return Result<Username>.Failure("Username cannot be empty.");

        if (value.Length < 3 || value.Length > 50)
            return Result<Username>.Failure("Username must be between 3 and 50 characters.");

        if (!ValidPattern.IsMatch(value))
            return Result<Username>.Failure("Username can only contain letters, digits, and underscores.");

        return Result<Username>.Success(new Username(value));
    }

    public override string ToString() => Value;
}
