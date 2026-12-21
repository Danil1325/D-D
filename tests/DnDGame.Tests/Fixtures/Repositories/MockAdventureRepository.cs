namespace DnDGame.MockData.Repositories;

public sealed class MockAdventureRepository(InMemoryGameDataStore store) : DnDGame.API.Persistence.Repositories.AdventureRepository(store);
