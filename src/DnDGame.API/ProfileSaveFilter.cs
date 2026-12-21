using DnDGame.MockData;
using Microsoft.AspNetCore.Mvc.Filters;

public sealed class ProfileSaveFilter(InMemoryGameDataStore store, JsonPlayerProfileStore profiles) : IAsyncActionFilter
{
    private static readonly SemaphoreSlim Gate = new(1, 1);

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var request = context.HttpContext.Request;
        if (HttpMethods.IsGet(request.Method) || HttpMethods.IsHead(request.Method))
        {
            await next();
            return;
        }

        await Gate.WaitAsync(context.HttpContext.RequestAborted);
        try
        {
            var result = await next();
            if (result.Exception == null) profiles.Save(store);
        }
        finally { Gate.Release(); }
    }
}
