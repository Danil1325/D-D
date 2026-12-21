namespace DnDGame.MockData.Repositories;

public sealed class MockDeckRepository(InMemoryGameDataStore store) : DnDGame.API.Persistence.Repositories.DeckRepository(store);
