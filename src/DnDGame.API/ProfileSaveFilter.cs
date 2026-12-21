using System.Security.Claims;
using DnDGame.API.Persistence;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.EntityFrameworkCore;

internal sealed class ProfileSaveFilter(GameUnitOfWork store, AshtoniaDbContext db,
    ArenaPersistence persistence) : IAsyncActionFilter
{

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var request = context.HttpContext.Request;
        await using var tx = await db.Database.BeginTransactionAsync();
        var readOnly = HttpMethods.IsGet(request.Method) || HttpMethods.IsHead(request.Method);
        await persistence.LockAsync(readOnly);
        await persistence.LoadAsync(store);
        var endpoint = context.HttpContext.GetEndpoint();
        if (endpoint?.Metadata.GetMetadata<IAuthorizeData>() != null &&
            endpoint.Metadata.GetMetadata<IAllowAnonymous>() == null &&
            (!int.TryParse(context.HttpContext.User.FindFirstValue(ClaimTypes.NameIdentifier), out var accountId) ||
             !store.Accounts.Any(account => account.Id == accountId && account.IsActive)))
        {
            await context.HttpContext.SignOutAsync();
            context.Result = new UnauthorizedResult();
            return;
        }

        var result = await next();
        if (result.Exception != null || result.Canceled ||
            result.Result is IStatusCodeActionResult { StatusCode: >= 400 }) return;
        if (!readOnly)
            await persistence.SaveAsync(store);
        await tx.CommitAsync();
    }
}
