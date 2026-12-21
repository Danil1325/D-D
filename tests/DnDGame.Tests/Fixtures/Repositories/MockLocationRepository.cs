namespace DnDGame.MockData.Repositories;

public sealed class MockLocationRepository(InMemoryGameDataStore store) : DnDGame.API.Persistence.Repositories.LocationRepository(store);
