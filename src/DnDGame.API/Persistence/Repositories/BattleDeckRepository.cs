using DnDGame.BusinessLayer.Repositories.Interfaces;
using DnDGame.Domain.Entities.Game;

namespace DnDGame.API.Persistence.Repositories;

public class BattleDeckRepository : IBattleDeckRepository
{
    private readonly GameUnitOfWork _store;

    public BattleDeckRepository(GameUnitOfWork store)
    {
        _store = store;
    }

    public Task<BattleDeck?> GetByIdAsync(int id)
    {
        var battleDeck = _store.BattleDecks.FirstOrDefault(bd => bd.Id == id);
        return Task.FromResult(battleDeck);
    }

    public Task<BattleDeck?> GetByBattleIdAsync(int battleId)
    {
        var battleDeck = _store.BattleDecks.FirstOrDefault(bd => bd.BattleId == battleId);
        return Task.FromResult(battleDeck);
    }

    public Task<BattleDeck> AddAsync(BattleDeck battleDeck)
    {
        battleDeck.Id = _store.GetNextBattleDeckId();
        _store.BattleDecks.Add(battleDeck);
        return Task.FromResult(battleDeck);
    }

    public Task UpdateAsync(BattleDeck battleDeck)
    {
        return Task.CompletedTask;
    }
}
