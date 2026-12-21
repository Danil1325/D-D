namespace DnDGame.MockData.Repositories;

public sealed class MockLocationDefinitionRepository(InMemoryGameDataStore store) : DnDGame.API.Persistence.Repositories.LocationDefinitionRepository(store);
