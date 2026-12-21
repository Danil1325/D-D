namespace DnDGame.MockData.Repositories;

public sealed class MockScenarioProgressRepository(InMemoryGameDataStore store) : DnDGame.API.Persistence.Repositories.ScenarioProgressRepository(store);
