namespace DnDGame.MockData.Repositories;

public sealed class MockClassRepository(InMemoryGameDataStore store) : DnDGame.API.Persistence.Repositories.ClassRepository(store);
