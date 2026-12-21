namespace DnDGame.MockData.Repositories;

public sealed class MockLocationProgressRepository(InMemoryGameDataStore store) : DnDGame.API.Persistence.Repositories.LocationProgressRepository(store);
