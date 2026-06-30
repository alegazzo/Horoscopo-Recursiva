using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace Horoscopo.Api.Extensions;

public static class ClaimsPrincipalExtensions
{
    public static Guid GetUserId(this ClaimsPrincipal principal)
    {
        // ASP.NET Core may map "sub" → ClaimTypes.NameIdentifier depending on the handler.
        // We check both to be safe.
        var value = principal.FindFirstValue(JwtRegisteredClaimNames.Sub)
                 ?? principal.FindFirstValue(ClaimTypes.NameIdentifier);

        return Guid.TryParse(value, out var id)
            ? id
            : throw new InvalidOperationException("User ID claim is missing or invalid in the JWT.");
    }
}
