namespace DnDGame.MockData.Repositories;

public sealed class MockStorySceneRepository(InMemoryGameDataStore store) : DnDGame.API.Persistence.Repositories.StorySceneRepository(store);
