using System.Globalization;
using DnDGame.BusinessLayer.Common.Errors;
using DnDGame.BusinessLayer.Common.Exceptions;
using DnDGame.BusinessLayer.Dtos.Shop;
using DnDGame.BusinessLayer.Repositories.Interfaces;
using DnDGame.BusinessLayer.Services.Interfaces;
using DnDGame.Domain.Entities.Characters;
using DnDGame.Domain.Entities.Shop;

namespace DnDGame.BusinessLayer.Services;

/// <summary>Application-service implementation of the Shop catalog and buy/sell flow. See <see cref="IShopService"/>.</summary>
public class ShopService : IShopService
{
    private readonly IShopItemRepository _shopItemRepository;
    private readonly ICharacterInventoryRepository _inventoryRepository;
    private readonly ICharacterRepository _characterRepository;
    private readonly ICurrentPlayerService _currentPlayerService;
    private readonly IGameSessionRepository? _gameSessionRepository;
    private readonly IBattleRepository? _battleRepository;

    public ShopService(
        IShopItemRepository shopItemRepository,
        ICharacterInventoryRepository inventoryRepository,
        ICharacterRepository characterRepository,
        ICurrentPlayerService currentPlayerService,
        IGameSessionRepository? gameSessionRepository = null,
        IBattleRepository? battleRepository = null)
    {
        _shopItemRepository = shopItemRepository;
        _inventoryRepository = inventoryRepository;
        _characterRepository = characterRepository;
        _currentPlayerService = currentPlayerService;
        _gameSessionRepository = gameSessionRepository;
        _battleRepository = battleRepository;
    }

    public async Task<IReadOnlyList<ShopItemDto>> GetCatalogAsync()
    {
        var items = await _shopItemRepository.GetAllAsync();
        return items
            .OrderBy(item => item.Id)
            .Select(ShopItemDto.FromDomain)
            .ToList();
    }

    public async Task<ShopStateDto> GetStateForCurrentPlayerAsync()
    {
        var character = await ResolveCurrentCharacterAsync();
        return await BuildShopStateAsync(character);
    }

    public async Task<ShopStateDto> BuyItemForCurrentPlayerAsync(int itemId)
    {
        var character = await ResolveCurrentCharacterAsync();

        var item = await _shopItemRepository.GetByIdAsync(itemId);
        if (item is null)
        {
            throw new DomainException(ErrorCodes.NotFound, $"Shop item {itemId} was not found.");
        }

        if (character.Gold < item.BuyPrice)
        {
            throw new DomainException(ShopErrorCodes.InsufficientGold, $"Character {character.Id} does not have enough gold to buy item {itemId}.");
        }

        character.Gold -= item.BuyPrice;
        await _characterRepository.UpdateAsync(character);

        var existing = await _inventoryRepository.GetAsync(character.Id, itemId);
        if (existing is null)
        {
            await _inventoryRepository.AddAsync(new CharacterInventoryEntry
            {
                PlayerId = character.Id,
                ShopItemId = itemId,
                Quantity = 1
            });
        }
        else
        {
            existing.Quantity += 1;
            await _inventoryRepository.UpdateAsync(existing);
        }

        return await BuildShopStateAsync(character);
    }

    public async Task<ShopStateDto> SellItemsForCurrentPlayerAsync(IReadOnlyList<SellItemRequestLineDto> items)
    {
        if (items is null || items.Count == 0)
        {
            throw new DomainException(ErrorCodes.ValidationError, "At least one item must be selected to sell.");
        }

        var character = await ResolveCurrentCharacterAsync();
        var inventory = await _inventoryRepository.GetByPlayerIdAsync(character.Id);
        var inventoryByItemId = inventory.ToDictionary(entry => entry.ShopItemId);

        // Merge duplicate lines for the same item, mirroring the frontend's
        // quantitiesToSell Map (src/pages/Shop/Shop.tsx playerReducer).
        var quantitiesToSell = new Dictionary<int, int>();
        foreach (var line in items)
        {
            if (line.Quantity <= 0)
            {
                throw new DomainException(ErrorCodes.ValidationError, "Each item's quantity must be positive.");
            }

            quantitiesToSell[line.ItemId] = quantitiesToSell.GetValueOrDefault(line.ItemId) + line.Quantity;
        }

        var equipped = await CountEquippedItemsAsync(character.Id);
        var totalValue = 0;
        var resolvedSales = new List<(CharacterInventoryEntry Entry, int Quantity)>();
        foreach (var (itemId, quantity) in quantitiesToSell)
        {
            if (!inventoryByItemId.TryGetValue(itemId, out var entry) || quantity > entry.Quantity)
            {
                throw new DomainException(ShopErrorCodes.InsufficientItemQuantity, $"Character {character.Id} does not own enough of item {itemId} to sell {quantity}.");
            }

            // An item equipped in an unfinished battle keeps granting its bonus there,
            // so the copies in use cannot be sold until they are unequipped.
            if (entry.Quantity - quantity < equipped.GetValueOrDefault(itemId))
            {
                throw new DomainException(ErrorCodes.Conflict, $"Item {itemId} is equipped in an unfinished battle. Unequip it before selling.");
            }

            var shopItem = await _shopItemRepository.GetByIdAsync(itemId)
                ?? throw new DomainException(ErrorCodes.NotFound, $"Shop item {itemId} was not found.");

            totalValue += shopItem.SellPrice * quantity;
            resolvedSales.Add((entry, quantity));
        }

        foreach (var (entry, quantity) in resolvedSales)
        {
            entry.Quantity -= quantity;
            await _inventoryRepository.UpdateAsync(entry);
        }

        character.Gold += totalValue;
        await _characterRepository.UpdateAsync(character);

        return await BuildShopStateAsync(character);
    }

    /// <summary>How many copies of each item are equipped across the character's in-progress battles.</summary>
    private async Task<Dictionary<int, int>> CountEquippedItemsAsync(int characterId)
    {
        var counts = new Dictionary<int, int>();
        if (_gameSessionRepository is null || _battleRepository is null)
        {
            return counts;
        }

        foreach (var session in await _gameSessionRepository.GetByCharacterIdAsync(characterId))
        {
            var battle = await _battleRepository.GetActiveByGameSessionIdAsync(session.Id);
            foreach (var itemId in battle?.Equipment.OfType<int>() ?? [])
            {
                counts[itemId] = counts.GetValueOrDefault(itemId) + 1;
            }
        }

        return counts;
    }

    private async Task<PlayerCharacter> ResolveCurrentCharacterAsync()
    {
        var currentPlayerId = _currentPlayerService.GetCurrentPlayerId();
        var ownerId = _currentPlayerService.GetCurrentOwnerId();
        var characters = await _characterRepository.GetAllAsync();
        var character = characters.FirstOrDefault(candidate => candidate.OwnerId == ownerId);
        if (character is null)
        {
            throw new DomainException(ErrorCodes.NotFound, $"No character was found for player {currentPlayerId}.");
        }

        return character;
    }

    private async Task<ShopStateDto> BuildShopStateAsync(PlayerCharacter character)
    {
        var inventory = await _inventoryRepository.GetByPlayerIdAsync(character.Id);
        var items = await _shopItemRepository.GetAllAsync();
        var itemsById = items.ToDictionary(item => item.Id);

        var entries = inventory
            .Where(entry => entry.Quantity > 0)
            .Select(entry => InventoryEntryDto.FromDomain(itemsById[entry.ShopItemId], entry.Quantity))
            .OrderBy(entry => entry.Name)
            .ToList();

        return new ShopStateDto
        {
            PlayerId = character.Id,
            Gold = character.Gold,
            Inventory = entries
        };
    }
}
