namespace DnDGame.MockData.Repositories;

public sealed class MockBattleRepository(InMemoryGameDataStore store) : DnDGame.API.Persistence.Repositories.BattleRepository(store);
