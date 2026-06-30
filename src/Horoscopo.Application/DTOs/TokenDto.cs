namespace Horoscopo.Application.DTOs;

public record TokenDto(
    string AccessToken,
    DateTime ExpiresAt,
    UserDto User);
