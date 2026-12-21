namespace DnDGame.MockData.Repositories;

public sealed class MockAchievementEventRepository(InMemoryGameDataStore store) : DnDGame.API.Persistence.Repositories.AchievementEventRepository(store);
