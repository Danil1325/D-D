using DnDGame.BusinessLayer.Repositories.Interfaces;
using DnDGame.Domain.Entities.Game;

namespace DnDGame.API.Persistence.Repositories;

public class StoryNodeRepository : IStoryNodeRepository
{
    private readonly GameUnitOfWork _store;

    public StoryNodeRepository(GameUnitOfWork store)
    {
        _store = store;
    }

    public Task<StoryNode?> GetByIdAsync(int id)
    {
        var node = _store.StoryNodes.FirstOrDefault(n => n.Id == id);
        return Task.FromResult(node is null ? null : GraphHydrator.HydrateNode(_store, node));
    }
}
