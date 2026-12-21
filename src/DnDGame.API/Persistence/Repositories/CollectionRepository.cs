using DnDGame.BusinessLayer.Repositories.Interfaces;
using DnDGame.Domain.Entities.Collection;

namespace DnDGame.API.Persistence.Repositories;

public class CollectionRepository : ICollectionRepository
{
    private readonly GameUnitOfWork _store;

    public CollectionRepository(GameUnitOfWork store)
    {
        _store = store;
    }

    public Task<IReadOnlyList<CollectionEntry>> GetAllAsync()
    {
        return Task.FromResult<IReadOnlyList<CollectionEntry>>(_store.CollectionEntries.ToList());
    }
}
