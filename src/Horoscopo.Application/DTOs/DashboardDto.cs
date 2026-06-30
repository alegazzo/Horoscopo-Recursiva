namespace Horoscopo.Application.DTOs;

public record DashboardDto(
    string Username,
    string ZodiacSign,
    int DaysUntilBirthday,
    string Horoscope,
    string Date);
