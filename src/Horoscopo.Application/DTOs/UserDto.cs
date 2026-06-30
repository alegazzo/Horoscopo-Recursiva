namespace Horoscopo.Application.DTOs;

public record UserDto(
    Guid Id,
    string Username,
    string Email,
    string BirthDate,
    string ZodiacSign);
