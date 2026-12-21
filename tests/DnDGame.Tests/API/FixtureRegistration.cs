using Microsoft.Extensions.DependencyInjection;
using DnDGame.MockData;
using DnDGame.API.Persistence;

namespace DnDGame.API.CompositionRoot;

internal static class FixtureRegistration
{
    public static IServiceCollection AddMockData(this IServiceCollection services)
    {
        services.AddGameRepositories();
        var fixture=MockDataBootstrapper.CreateSeededStore();
        services.AddSingleton(fixture);
        services.AddSingleton<GameUnitOfWork>(fixture);
        new StarterFixture(fixture).Seed();
        return services;
    }
}
