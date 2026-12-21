using DnDGame.BusinessLayer.Repositories.Interfaces;
using DnDGame.Domain.Entities.Shop;

namespace DnDGame.MockData.Repositories;

public class MockCharacterInventoryRepository : ICharacterInventoryRepository
{
    private readonly InMemoryGameDataStore _store;

    public MockCharacterInventoryRepository(InMemoryGameDataStore store)
    {
        _store = store;
    }

    public Task<IReadOnlyList<CharacterInventoryEntry>> GetByPlayerIdAsync(int playerId)
    {
        var rows = _store.CharacterInventoryEntries.Where(entry => entry.PlayerId == playerId).ToList();
        return Task.FromResult<IReadOnlyList<CharacterInventoryEntry>>(rows);
    }

    public Task<CharacterInventoryEntry?> GetAsync(int playerId, int shopItemId)
    {
        var row = _store.CharacterInventoryEntries.FirstOrDefault(
            entry => entry.PlayerId == playerId && entry.ShopItemId == shopItemId);
        return Task.FromResult(row);
    }

    public Task<CharacterInventoryEntry> AddAsync(CharacterInventoryEntry entry)
    {
        _store.CharacterInventoryEntries.Add(entry);
        return Task.FromResult(entry);
    }

    public Task UpdateAsync(CharacterInventoryEntry entry)
    {
        if (entry.Quantity == 0)
        {
            var sessions = _store.GameSessions.Where(s => s.CharacterId == entry.PlayerId).Select(s => s.Id).ToHashSet();
            foreach (var battle in _store.Battles.Where(b => sessions.Contains(b.GameSessionId)))
            {
                var slot = Array.IndexOf(battle.Equipment, (int?)entry.ShopItemId);
                if (slot >= 0) battle.SetEquipment(slot, null);
            }
        }
        return Task.CompletedTask;
    }
}
