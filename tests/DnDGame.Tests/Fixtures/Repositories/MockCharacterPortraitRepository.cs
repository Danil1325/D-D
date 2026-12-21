namespace DnDGame.MockData.Repositories;

public sealed class MockCharacterPortraitRepository(InMemoryGameDataStore store) : DnDGame.API.Persistence.Repositories.CharacterPortraitRepository(store);
