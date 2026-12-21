namespace DnDGame.MockData.Repositories;

public sealed class MockSkillDefinitionRepository(InMemoryGameDataStore store) : DnDGame.API.Persistence.Repositories.SkillDefinitionRepository(store);
