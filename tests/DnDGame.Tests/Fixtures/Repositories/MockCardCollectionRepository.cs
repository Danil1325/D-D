namespace DnDGame.MockData.Repositories;

public sealed class MockCardCollectionRepository(InMemoryGameDataStore store) : DnDGame.API.Persistence.Repositories.CardCollectionRepository(store);
