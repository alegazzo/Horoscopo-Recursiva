using Horoscopo.Application.DTOs;
using Horoscopo.Domain.Entities;

namespace Horoscopo.Application.Mappings;

public static class UserMappings
{
    public static UserDto ToDto(this User user) => new(
        user.Id,
        user.Username.Value,
        user.Email.Value,
        user.BirthDate.Value.ToString("yyyy-MM-dd"),
        user.ZodiacSign.DisplayName);
}
