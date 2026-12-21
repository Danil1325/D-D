namespace DnDGame.MockData.Repositories;

public sealed class MockTalentRepository(InMemoryGameDataStore store) : DnDGame.API.Persistence.Repositories.TalentRepository(store);
