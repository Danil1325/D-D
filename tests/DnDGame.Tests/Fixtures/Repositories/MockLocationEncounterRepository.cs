namespace DnDGame.MockData.Repositories;

public sealed class MockLocationEncounterRepository(InMemoryGameDataStore store) : DnDGame.API.Persistence.Repositories.LocationEncounterRepository(store);
