namespace DnDGame.MockData.Repositories;

public sealed class MockCharacterSkillRepository(InMemoryGameDataStore store) : DnDGame.API.Persistence.Repositories.CharacterSkillRepository(store);
