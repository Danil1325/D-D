namespace DnDGame.MockData.Repositories;

public sealed class MockShopItemRepository(InMemoryGameDataStore store) : DnDGame.API.Persistence.Repositories.ShopItemRepository(store);
