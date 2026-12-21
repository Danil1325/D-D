using DnDGame.BusinessLayer.Repositories.Interfaces;
using DnDGame.Domain.Entities.Shop;

namespace DnDGame.API.Persistence.Repositories;

public class ShopItemRepository : IShopItemRepository
{
    private readonly GameUnitOfWork _store;

    public ShopItemRepository(GameUnitOfWork store)
    {
        _store = store;
    }

    public Task<IReadOnlyList<ShopItem>> GetAllAsync()
    {
        return Task.FromResult<IReadOnlyList<ShopItem>>(_store.ShopItems.ToList());
    }

    public Task<ShopItem?> GetByIdAsync(int id)
    {
        var item = _store.ShopItems.FirstOrDefault(candidate => candidate.Id == id);
        return Task.FromResult(item);
    }
}
