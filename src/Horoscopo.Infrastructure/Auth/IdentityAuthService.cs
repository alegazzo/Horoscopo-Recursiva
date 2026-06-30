using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Horoscopo.Application.DTOs;
using Horoscopo.Application.Interfaces;
using Horoscopo.Application.Mappings;
using Horoscopo.Domain.Common;
using Horoscopo.Domain.Entities;
using Horoscopo.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Horoscopo.Infrastructure.Auth;

public sealed class IdentityAuthService : IAuthService
{
    private readonly UserManager<AppUser> _userManager;
    private readonly IOptions<JwtOptions> _jwtOptions;

    public IdentityAuthService(UserManager<AppUser> userManager, IOptions<JwtOptions> jwtOptions)
    {
        _userManager = userManager;
        _jwtOptions = jwtOptions;
    }

    public async Task<Result<Guid>> CreateUserAsync(User user, string password, CancellationToken ct = default)
    {
        var appUser = new AppUser
        {
            Id = user.Id,
            UserName = user.Username.Value,
            NormalizedUserName = _userManager.NormalizeName(user.Username.Value),
            Email = user.Email.Value,
            NormalizedEmail = _userManager.NormalizeEmail(user.Email.Value),
            BirthDate = user.BirthDate.Value,
            ZodiacSign = user.ZodiacSign.DisplayName,
            CreatedAt = user.CreatedAt
        };

        var result = await _userManager.CreateAsync(appUser, password);

        if (!result.Succeeded)
        {
            var errors = string.Join(" ", result.Errors.Select(e => e.Description));
            return Result<Guid>.Failure(errors);
        }

        return Result<Guid>.Success(appUser.Id);
    }

    public async Task<Result> CheckPasswordAsync(string email, string password, CancellationToken ct = default)
    {
        var appUser = await _userManager.FindByEmailAsync(email);
        if (appUser is null) return Result.Failure("Invalid email or password.");

        var valid = await _userManager.CheckPasswordAsync(appUser, password);
        return valid ? Result.Success() : Result.Failure("Invalid email or password.");
    }

    public Task<TokenDto> GenerateTokenAsync(User user, CancellationToken ct = default)
    {
        var options = _jwtOptions.Value;
        var expiry = DateTime.UtcNow.AddHours(options.ExpiryHours);

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, user.Email.Value),
            new Claim("username", user.Username.Value),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(options.Secret));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: options.Issuer,
            audience: options.Audience,
            claims: claims,
            expires: expiry,
            signingCredentials: creds);

        var tokenString = new JwtSecurityTokenHandler().WriteToken(token);

        return Task.FromResult(new TokenDto(tokenString, expiry, user.ToDto()));
    }

    public async Task<Result> UpdatePasswordAsync(
        Guid userId, string currentPassword, string newPassword, CancellationToken ct = default)
    {
        var appUser = await _userManager.FindByIdAsync(userId.ToString());
        if (appUser is null) return Result.Failure("User not found.");

        var result = await _userManager.ChangePasswordAsync(appUser, currentPassword, newPassword);

        if (!result.Succeeded)
        {
            var errors = string.Join(" ", result.Errors.Select(e => e.Description));
            return Result.Failure(errors);
        }

        return Result.Success();
    }
}
