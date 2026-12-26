using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace Ledger.Api.Auth;

public static class ClaimsExtensions
{
    /// <summary>The authenticated user's id from the JWT `sub` claim, or null.</summary>
    public static Guid? UserId(this ClaimsPrincipal principal)
    {
        var raw = principal.FindFirstValue(JwtRegisteredClaimNames.Sub)
                  ?? principal.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(raw, out var id) ? id : null;
    }

    public static Guid RequireUserId(this ClaimsPrincipal principal) =>
        principal.UserId() ?? throw new UnauthorizedAccessException();
}
