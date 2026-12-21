namespace DnDGame.MockData.Repositories;

public sealed class MockCharacterInventoryRepository(InMemoryGameDataStore store) : DnDGame.API.Persistence.Repositories.CharacterInventoryRepository(store);
