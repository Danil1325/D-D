namespace DnDGame.MockData.Repositories;

public sealed class MockPlayerQuestRepository(InMemoryGameDataStore store) : DnDGame.API.Persistence.Repositories.PlayerQuestRepository(store);
