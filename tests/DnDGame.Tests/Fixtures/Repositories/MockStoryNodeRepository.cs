namespace DnDGame.MockData.Repositories;

public sealed class MockStoryNodeRepository(InMemoryGameDataStore store) : DnDGame.API.Persistence.Repositories.StoryNodeRepository(store);
