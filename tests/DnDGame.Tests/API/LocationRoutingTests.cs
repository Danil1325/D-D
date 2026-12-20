using DnDGame.API.Controllers;
using Microsoft.AspNetCore.Mvc.ActionConstraints;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace DnDGame.Tests.API;

public class LocationRoutingTests
{
    [Fact]
    public void LocationRoutes_HaveExactlyOneActionPerHttpMethodAndTemplate()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddControllers().AddApplicationPart(typeof(LocationsController).Assembly);
        using var provider = services.BuildServiceProvider();
        var actions = provider.GetRequiredService<IActionDescriptorCollectionProvider>()
            .ActionDescriptors.Items.OfType<ControllerActionDescriptor>()
            .Where(action => action.AttributeRouteInfo?.Template?.StartsWith("api/locations") == true)
            .ToList();

        Assert.Equal(6, actions.Count);
        Assert.All(actions, action => Assert.Equal(typeof(LocationsController), action.ControllerTypeInfo.AsType()));
        var routes = actions.SelectMany(action => action.ActionConstraints!
            .OfType<HttpMethodActionConstraint>()
            .SelectMany(constraint => constraint.HttpMethods.Select(method =>
                $"{method} {action.AttributeRouteInfo!.Template}"))).ToList();
        Assert.Equal(new[]
        {
            "GET api/locations",
            "GET api/locations/{locationId:int}",
            "GET api/locations/{locationId:int}/enemies",
            "GET api/locations/player/{playerId:int}",
            "GET api/locations/player/{playerId:int}/route",
            "POST api/locations/travel"
        }.OrderBy(route => route), routes.OrderBy(route => route));
    }
}
