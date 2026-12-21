namespace DnDGame.MockData.Repositories;

public sealed class MockAchievementRepository(InMemoryGameDataStore store) : DnDGame.API.Persistence.Repositories.AchievementRepository(store);
