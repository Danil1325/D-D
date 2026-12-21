using DnDGame.BusinessLayer.Common.Errors;
using DnDGame.BusinessLayer.Common.Exceptions;
using DnDGame.BusinessLayer.Dtos.Battles;
using DnDGame.BusinessLayer.Dtos.Characters;
using DnDGame.BusinessLayer.Services.Interfaces;
using DnDGame.BusinessLayer.Models;
using LocationId = DnDGame.Domain.Entities.Locations.LocationId;
using DnDGame.Domain.Entities.Cards;
using DnDGame.Domain.Entities.Game;
using DnDGame.Domain.Enums;

namespace DnDGame.API.Persistence;

public sealed class ArenaService(GameUnitOfWork store, ICharacterService characters,
    IBattleService battles, ILocationEncounterService encounters)
{
    private static readonly SemaphoreSlim StartGate = new(1, 1);
    private const int WarriorClassId = 2;

    public record Save(int BattleId, int LocationId, int Round);

    public Save[] GetSaves(int accountId)
    {
        var hero = store.Accounts.SingleOrDefault(a => a.Id == accountId)?.CharacterId;
        return (from session in store.GameSessions
                where session.CharacterId == hero && session.IsArenaSession
                join battle in store.Battles on session.Id equals battle.GameSessionId
                where battle.Arena != null && battle.ArenaLocationId.HasValue && battle.Status == GameSessionStatus.InProgress
                orderby battle.Id descending
                select new Save(battle.Id, battle.ArenaLocationId.GetValueOrDefault(), battle.CurrentRound)).ToArray();
    }

    public async Task<BattleStateDto> UseItemAsync(int battleId, int itemId)
    {
        var state = await battles.GetBattleStateAsync(battleId); // validates ownership
        var battle = store.Battles.Single(b => b.Id == battleId);
        if (!state.CanEndTurn || battle.Arena == null)
            throw new DomainException(ErrorCodes.Conflict, "Items require an active Arena turn.");
        var hero = store.GameSessions.Single(s => s.Id == battle.GameSessionId).CharacterId;
        var entry = store.CharacterInventoryEntries.SingleOrDefault(i =>
            i.PlayerId == hero && i.ShopItemId == itemId && i.Quantity > 0)
            ?? throw new DomainException(ErrorCodes.NotFound, "Item not in inventory.");
        var item = store.ShopItems.Single(i => i.Id == itemId);
        if (item.Category == ShopItemCategory.Potions)
        {
            if (item.Code.Contains("healing") || item.Code.Contains("vitality"))
            {
                if (battle.PlayerCurrentHealth >= battle.PlayerMaxHealth)
                    throw new DomainException(ErrorCodes.Conflict, "Health is full.");
                battle.PlayerCurrentHealth = Math.Min(battle.PlayerMaxHealth, battle.PlayerCurrentHealth + 10);
            }
            else if (item.Code.Contains("mana") || item.Code.Contains("speed"))
            {
                if (battle.CurrentPlayerEnergy >= battle.MaxPlayerEnergyPerTurn)
                    throw new DomainException(ErrorCodes.Conflict, "Energy is full.");
                battle.CurrentPlayerEnergy = Math.Min(battle.MaxPlayerEnergyPerTurn, battle.CurrentPlayerEnergy + 2);
            }
            else store.BattleDecks.Single(d => d.BattleId == battleId).CurrentBlock += 5;
            entry.Quantity--;
        }
        else
        {
            var slot = Array.IndexOf(battle.Equipment, (int?)itemId);
            if (slot >= 0) battle.SetEquipment(slot, null);
            else battle.SetEquipment(item.Category switch
            {
                ShopItemCategory.Weapons => 0,
                ShopItemCategory.Armor => 1,
                _ => battle.Equipment[2] == null ? 2
                    : battle.Equipment[3] == null ? 3
                    : throw new DomainException(ErrorCodes.Conflict, "Both charm slots are full. Unequip a charm first.")
            }, itemId);
        }
        battle.BattleLog.Add(new(battle.CurrentRound, "Player", "Inventory", result: item.Name));
        return await battles.GetBattleStateAsync(battleId);
    }

    public async Task<BattleStateDto?> GetActiveAsync(int accountId)
    {
        await StartGate.WaitAsync();
        try
        {
            var characterId = store.Accounts.SingleOrDefault(account => account.Id == accountId)?.CharacterId;
            if (characterId is null) return null;

            var sessionIds = store.GameSessions.Where(session => session.CharacterId == characterId)
                .Select(session => session.Id).ToHashSet();
            var activeBattle = store.Battles.LastOrDefault(battle => sessionIds.Contains(battle.GameSessionId) &&
                battle.Status == GameSessionStatus.InProgress);
            return activeBattle is null ? null : await battles.GetBattleStateAsync(activeBattle.Id);
        }
        finally
        {
            StartGate.Release();
        }
    }

    public async Task<BattleStateDto> StartAsync(int accountId, ArenaStartRequest request)
    {
        await StartGate.WaitAsync();
        try
        {
            if (request.ArenaLocationId is int arenaLocation &&
                (!Enum.IsDefined((LocationId)arenaLocation) || request.LocationId.HasValue || request.EnemyId.HasValue))
                throw new DomainException(ErrorCodes.ValidationError, "Invalid standalone arena location.");

            var account = store.Accounts.SingleOrDefault(account => account.Id == accountId)
                ?? throw new DomainException(ErrorCodes.NotFound, "Account was not found.");
            if (account.CharacterId is null)
                await characters.CreateAsync(accountId, new CreateCharacterRequestDto
                {
                    Name = account.Username, RaceId = request.RaceId, ClassId = request.ClassId
                });
            var character = store.Characters.Single(character => character.Id == account.CharacterId);
            if (request.EnemyId.HasValue && !request.LocationId.HasValue)
                throw new DomainException(ErrorCodes.ValidationError, "A location is required when selecting an enemy.");
            var session = request.LocationId.HasValue
                ? store.GameSessions.FirstOrDefault(session => session.CharacterId == character.Id &&
                    store.ScenarioProgresses.Any(progress => progress.GameSessionId == session.Id))
                : store.GameSessions.FirstOrDefault(session =>
                session.CharacterId == character.Id && session.IsArenaSession && session.ArenaLocationId == request.ArenaLocationId);
            if (session is null)
            {
                if (request.LocationId.HasValue)
                    throw new DomainException(ErrorCodes.NotFound, "Start the story before this encounter.");
                session = new GameSession
                {
                    Id = store.GetNextGameSessionId(), CharacterId = character.Id,
                    StartedAt = DateTime.UtcNow,
                    ArenaLocationId = request.ArenaLocationId,
                    IsArenaSession = true
                };
                store.GameSessions.Add(session);
            }
            if (request.LocationId is int requestedLocation)
            {
                var progress = store.ScenarioProgresses.Single(progress => progress.GameSessionId == session.Id);
                var hasVisitedLocation = store.StoryScenes.Any(scene => scene.LocationId == requestedLocation &&
                    (scene.Id == progress.CurrentSceneId || progress.VisitedSceneIds.Contains(scene.Id)));
                if (!hasVisitedLocation && !progress.UnlockedLocationIds.Contains(requestedLocation))
                    throw new DomainException(ErrorCodes.Conflict, "This location has not been reached in the campaign.");
            }

            var active = store.Battles.FirstOrDefault(battle =>
                battle.GameSessionId == session.Id && battle.Status == GameSessionStatus.InProgress);
            if (active != null)
            {
                if (active.Id != request.ReplaceBattleId || active.Arena == null || request.RulesVersion != 2 || !session.IsArenaSession)
                    return await battles.GetBattleStateAsync(active.Id);
                active.Status = GameSessionStatus.Abandoned;
                active.CompletedAt = DateTime.UtcNow;
            }

            var enemyId = request.EnemyId;
            if (request.LocationId is int location && enemyId is null)
            {
                var available = await encounters.GetAvailableEncountersAsync(new EncounterSelectionContext((LocationId)location, session.Id, IgnoreLevelRequirement: true));
                enemyId = available.AvailableEncounters.FirstOrDefault()?.EnemyId
                    ?? throw new DomainException(ErrorCodes.Conflict, "No encounters are available at this location.");
            }

            var standalone = request.RulesVersion == 2 && request.LocationId == null;
            var deckName = standalone ? $"Arena class {character.ClassId}" : "Arena starter";
            var deck = store.Decks.FirstOrDefault(deck => deck.CharacterId == character.Id && deck.Name == deckName);
            var starter = store.Starters[character.ClassId];
            var definitions = starter.Select(row => store.Cards.Single(c => c.Id == row.CardId)).ToList();
            // Story decks used to be built from the Warrior starter for every class.
            // Rebuild an untouched one so the character plays with their own class's cards.
            var hasWarriorStarter = deck != null && !standalone && character.ClassId != WarriorClassId &&
                deck.Cards.Select(card => card.Id).Order().SequenceEqual(
                    store.Starters[WarriorClassId].SelectMany(row => Enumerable.Repeat(row.CardId, row.Quantity)).Order());
            if (deck is null || hasWarriorStarter)
            {
                var cards = definitions.SelectMany((card,index) => Enumerable.Repeat(card, starter[index].Quantity)).ToList();
                if (deck is null)
                {
                    deck = new Deck { Id = store.GetNextDeckId(), CharacterId = character.Id, Name = deckName, Cards = cards };
                    store.Decks.Add(deck);
                }
                else deck.Cards = cards;
                var collection = store.CardCollections.FirstOrDefault(collection => collection.PlayerCharacterId == character.Id);
                if (collection is null)
                {
                    collection = new CardCollection(character.Id);
                    store.CardCollections.Add(collection);
                }
                foreach (var definition in definitions)
                {
                    var owned = collection.Cards.FirstOrDefault(card => card.CardId == definition.Id)
                        ?? collection.AddLockedCard(definition.Id, CardVisibilityRule.HideAll);
                    owned.Card = definition;
                    owned.Unlock(new LevelCardUnlockRule(definition.Id, 1), character);
                    var quantity = starter.Single(s => s.CardId == definition.Id).Quantity;
                    if (owned.Quantity < quantity) owned.AddCopies(quantity - owned.Quantity);
                }
            }
            if (request.LocationId.HasValue || request.RulesVersion == 1) character.CurrentHealth = character.MaxHealth;
            if (enemyId is int selectedEnemy && request.LocationId is int locationId)
                return await battles.StartLocationEncounterBattleAsync(new StartLocationEncounterBattleRequestDto
                {
                    GameSessionId = session.Id, DeckId = deck.Id, EnemyId = selectedEnemy,
                    LocationId = (LocationId)locationId,
                    // A fight the story leads into must happen even if the location's
                    // recommended level is above the hero's (e.g. Darkstorm Keep, level 8+).
                    IgnoreLevelRequirement = true
                });
            try
            {
                return await battles.StartBattleAsync(new StartBattleRequestDto { GameSessionId = session.Id, DeckId = deck.Id, TwoDice = request.RulesVersion == 2 });
            }
            catch
            {
                if (active != null)
                {
                    active.Status = GameSessionStatus.InProgress;
                    active.CompletedAt = null;
                }
                throw;
            }
        }
        finally { StartGate.Release(); }
    }

}
