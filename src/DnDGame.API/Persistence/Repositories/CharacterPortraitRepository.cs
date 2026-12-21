using DnDGame.BusinessLayer.Repositories.Interfaces;
using DnDGame.Domain.Entities.Portraits;

namespace DnDGame.API.Persistence.Repositories;

public class CharacterPortraitRepository : ICharacterPortraitRepository
{
    private readonly GameUnitOfWork _store;

    public CharacterPortraitRepository(GameUnitOfWork store)
    {
        _store = store;
    }

    public Task<IReadOnlyList<CharacterPortrait>> GetAllAsync()
    {
        IReadOnlyList<CharacterPortrait> portraits = _store.Portraits.ToList();
        return Task.FromResult(portraits);
    }

    public Task<CharacterPortrait?> GetByRaceAndClassAsync(int raceId, int classId)
    {
        var portrait = _store.Portraits.FirstOrDefault(p => p.RaceId == raceId && p.ClassId == classId);
        return Task.FromResult(portrait);
    }
}
