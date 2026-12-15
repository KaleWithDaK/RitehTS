using System.Security.Claims;
using Microsoft.IdentityModel.JsonWebTokens;

namespace API_RitehTS.Extensions;

public static class ClaimsPrincipalExtensions
{
    public static Guid GetUserId(this ClaimsPrincipal user) =>
        Guid.Parse(user.FindFirst(JwtRegisteredClaimNames.Sub)!.Value);
}
