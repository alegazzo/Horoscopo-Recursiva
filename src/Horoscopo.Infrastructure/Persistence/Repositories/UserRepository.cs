using Horoscopo.Domain.Entities;
using Horoscopo.Domain.Interfaces;
using Horoscopo.Domain.ValueObjects;
using Microsoft.AspNetCore.Identity;

namespace Horoscopo.Infrastructure.Persistence.Repositories;

public sealed class UserRepository : IUserRepository
{
    private readonly UserManager<AppUser> _userManager;

    public UserRepository(UserManager<AppUser> userManager) => _userManager = userManager;

    public async Task<User?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var appUser = await _userManager.FindByIdAsync(id.ToString());
        return appUser is null ? null : MapToDomain(appUser);
    }

    public async Task<User?> GetByEmailAsync(string email, CancellationToken ct = default)
    {
        var appUser = await _userManager.FindByEmailAsync(email);
        return appUser is null ? null : MapToDomain(appUser);
    }

    public async Task<bool> ExistsByEmailAsync(string email, CancellationToken ct = default) =>
        await _userManager.FindByEmailAsync(email) is not null;

    public async Task<bool> ExistsByUsernameAsync(string username, CancellationToken ct = default) =>
        await _userManager.FindByNameAsync(username) is not null;

    public async Task UpdateAsync(User user, CancellationToken ct = default)
    {
        var appUser = await _userManager.FindByIdAsync(user.Id.ToString());
        if (appUser is null) return;

        appUser.Email = user.Email.Value;
        appUser.NormalizedEmail = _userManager.NormalizeEmail(user.Email.Value);
        appUser.BirthDate = user.BirthDate.Value;
        appUser.ZodiacSign = user.ZodiacSign.DisplayName;

        await _userManager.UpdateAsync(appUser);
    }

    // Data from the DB was already validated at creation time — safe to use Value!
    private static User MapToDomain(AppUser appUser) =>
        User.Reconstitute(
            appUser.Id,
            Username.Create(appUser.UserName!).Value!,
            Email.Create(appUser.Email!).Value!,
            BirthDate.Create(appUser.BirthDate).Value!,
            appUser.CreatedAt);
}
