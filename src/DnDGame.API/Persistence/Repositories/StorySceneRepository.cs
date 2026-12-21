using DnDGame.BusinessLayer.Repositories.Interfaces;
using DnDGame.Domain.Entities.Game;

namespace DnDGame.API.Persistence.Repositories;

public class StorySceneRepository : IStorySceneRepository
{
    private readonly GameUnitOfWork _store;

    public StorySceneRepository(GameUnitOfWork store)
    {
        _store = store;
    }

    public Task<IReadOnlyList<StoryScene>> GetAllAsync()
    {
        return Task.FromResult<IReadOnlyList<StoryScene>>(_store.StoryScenes.ToList());
    }

    public Task<StoryScene?> GetByIdAsync(int id)
    {
        return Task.FromResult(_store.StoryScenes.FirstOrDefault(scene => scene.Id == id));
    }
}