namespace DnDGame.MockData.Repositories;

public sealed class MockRaceRepository(InMemoryGameDataStore store) : DnDGame.API.Persistence.Repositories.RaceRepository(store);
