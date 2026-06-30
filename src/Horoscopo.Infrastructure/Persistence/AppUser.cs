using Microsoft.AspNetCore.Identity;

namespace Horoscopo.Infrastructure.Persistence;

public sealed class AppUser : IdentityUser<Guid>
{
    public DateOnly BirthDate { get; set; }
    public string ZodiacSign { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
