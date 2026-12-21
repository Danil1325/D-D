namespace DnDGame.MockData.Repositories;

public sealed class MockEnemyRepository(InMemoryGameDataStore store) : DnDGame.API.Persistence.Repositories.EnemyRepository(store);
