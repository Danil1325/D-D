using DnDGame.BusinessLayer.Repositories.Interfaces;
using DnDGame.Domain.Entities.Talents;

namespace DnDGame.API.Persistence.Repositories;

public class TalentRepository : ITalentRepository
{
    private readonly GameUnitOfWork _store;

    public TalentRepository(GameUnitOfWork store)
    {
        _store = store;
    }

    public Task<IReadOnlyList<Talent>> GetAllAsync()
    {
        IReadOnlyList<Talent> talents = _store.Talents.ToList();
        return Task.FromResult(talents);
    }

    public Task<Talent?> GetByIdAsync(int id)
    {
        var talent = _store.Talents.FirstOrDefault(t => t.Id == id);
        return Task.FromResult(talent);
    }
}
