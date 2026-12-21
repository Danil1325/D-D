namespace DnDGame.MockData.Repositories;

public sealed class MockCollectionRepository(InMemoryGameDataStore store) : DnDGame.API.Persistence.Repositories.CollectionRepository(store);
