namespace DnDGame.MockData.Repositories;

public sealed class MockAchievementProgressRepository(InMemoryGameDataStore store) : DnDGame.API.Persistence.Repositories.AchievementProgressRepository(store);
