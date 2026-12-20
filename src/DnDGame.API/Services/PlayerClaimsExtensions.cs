using System.Globalization;
using System.Security.Claims;

namespace DnDGame.API.Services;

internal static class PlayerClaimsExtensions
{
    public static bool OwnsPlayer(this ClaimsPrincipal user, int playerId) =>
        user.Identity?.IsAuthenticated is true && playerId > 0 &&
        int.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), NumberStyles.None,
            CultureInfo.InvariantCulture, out var ownerId) && ownerId == playerId;
}
