namespace Horoscopo.Application.DTOs;

public record UpdateProfileRequest(
    string Email,
    string BirthDate,
    string? CurrentPassword,
    string? NewPassword);
