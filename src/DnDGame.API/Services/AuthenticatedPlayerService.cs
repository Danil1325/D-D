using System.Security.Claims;
using DnDGame.BusinessLayer.Common.Errors;
using DnDGame.BusinessLayer.Common.Exceptions;
using DnDGame.BusinessLayer.Repositories.Interfaces;
using DnDGame.BusinessLayer.Services.Interfaces;
using DnDGame.MockData.Services;

namespace DnDGame.API.Services;

public sealed class AuthenticatedPlayerService(IHttpContextAccessor context, IAccountRepository accounts) : ICurrentPlayerService
{
    public string GetCurrentOwnerId()
    {
        if (context.HttpContext is null) return MockCurrentPlayerService.MockPlayerId.ToString(System.Globalization.CultureInfo.InvariantCulture);
        var user = context.HttpContext.User;
        if (user.Identity?.IsAuthenticated != true ||
            !int.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var accountId))
            throw new DomainException("UNAUTHORIZED", "Please sign in to play.");
        return accountId.ToString(System.Globalization.CultureInfo.InvariantCulture);
    }

    public int GetCurrentPlayerId()
    {
        if (context.HttpContext is null) return MockCurrentPlayerService.MockPlayerId;
        var user = context.HttpContext.User;
        if (user.Identity?.IsAuthenticated != true ||
            !int.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var accountId))
            throw new DomainException("UNAUTHORIZED", "Please sign in to play.");
        var account = accounts.GetByIdAsync(accountId).GetAwaiter().GetResult();
        return account?.CharacterId
            ?? throw new DomainException(ErrorCodes.NotFound, "Create a character before entering battle.");
    }
}
