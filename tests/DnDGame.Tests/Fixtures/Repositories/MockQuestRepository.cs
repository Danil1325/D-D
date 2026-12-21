namespace DnDGame.MockData.Repositories;

public sealed class MockQuestRepository(InMemoryGameDataStore store) : DnDGame.API.Persistence.Repositories.QuestRepository(store);
