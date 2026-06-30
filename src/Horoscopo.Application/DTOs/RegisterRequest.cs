namespace Horoscopo.Application.DTOs;

public record RegisterRequest(
    string Username,
    string Email,
    string BirthDate,
    string Password);
