namespace DnDGame.MockData.Repositories;

public sealed class MockCharacterRepository(InMemoryGameDataStore store) : DnDGame.API.Persistence.Repositories.CharacterRepository(store);
