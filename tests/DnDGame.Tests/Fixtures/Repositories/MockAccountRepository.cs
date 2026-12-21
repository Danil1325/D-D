namespace DnDGame.MockData.Repositories;

public sealed class MockAccountRepository(InMemoryGameDataStore store) : DnDGame.API.Persistence.Repositories.AccountRepository(store);
