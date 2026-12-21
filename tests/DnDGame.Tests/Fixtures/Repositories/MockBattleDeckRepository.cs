namespace DnDGame.MockData.Repositories;

public sealed class MockBattleDeckRepository(InMemoryGameDataStore store) : DnDGame.API.Persistence.Repositories.BattleDeckRepository(store);
