namespace DnDGame.MockData.Repositories;

public sealed class MockGameSessionRepository(InMemoryGameDataStore store) : DnDGame.API.Persistence.Repositories.GameSessionRepository(store);
