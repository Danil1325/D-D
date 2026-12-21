using DnDGame.BusinessLayer.Repositories.Interfaces;
using DnDGame.Domain.Entities.Locations;

namespace DnDGame.API.Persistence.Repositories;

public class LocationEncounterRepository : ILocationEncounterRepository
{
    private readonly GameUnitOfWork _store;

    public LocationEncounterRepository(GameUnitOfWork store)
    {
        _store = store;
    }

    public Task<LocationEncounterDefinition?> GetByLocationIdAsync(LocationId locationId)
    {
        var definition = _store.LocationEncounterDefinitions.FirstOrDefault(d => d.LocationId == locationId);
        return Task.FromResult(definition);
    }
}
