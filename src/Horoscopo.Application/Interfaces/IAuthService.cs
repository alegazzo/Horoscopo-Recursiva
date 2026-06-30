using Horoscopo.Application.DTOs;
using Horoscopo.Domain.Common;
using Horoscopo.Domain.Entities;

namespace Horoscopo.Application.Interfaces;

public interface IAuthService
{
    Task<Result<Guid>> CreateUserAsync(User user, string password, CancellationToken ct = default);
    Task<Result> CheckPasswordAsync(string email, string password, CancellationToken ct = default);
    Task<TokenDto> GenerateTokenAsync(User user, CancellationToken ct = default);
    Task<Result> UpdatePasswordAsync(Guid userId, string currentPassword, string newPassword, CancellationToken ct = default);
}
