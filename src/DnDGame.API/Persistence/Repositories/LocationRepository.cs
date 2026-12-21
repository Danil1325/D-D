using DnDGame.BusinessLayer.Repositories.Interfaces;
using DnDGame.Domain.Entities.Game;

namespace DnDGame.API.Persistence.Repositories;

public class LocationRepository : ILocationRepository
{
    private readonly GameUnitOfWork _store;

    public LocationRepository(GameUnitOfWork store)
    {
        _store = store;
    }

    public Task<IReadOnlyList<Location>> GetAllAsync()
    {
        return Task.FromResult<IReadOnlyList<Location>>(_store.Locations.ToList());
    }

    public Task<Location?> GetByIdAsync(int id)
    {
        return Task.FromResult(_store.Locations.FirstOrDefault(location => location.Id == id));
    }
}