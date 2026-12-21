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

namespace DnDGame.MockData;

/// <summary>Mock-storage bootstrap for the real battle engine's introductory arena.</summary>
public sealed class ArenaService(InMemoryGameDataStore store, ICharacterService characters,
    IBattleService battles, ILocationEncounterService encounters)
{
    private static readonly SemaphoreSlim StartGate = new(1, 1);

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
                _ => battle.Equipment[2] == null ? 2 : 3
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
                var available = await encounters.GetAvailableEncountersAsync(new EncounterSelectionContext((LocationId)location, session.Id));
                enemyId = available.AvailableEncounters.FirstOrDefault()?.EnemyId
                    ?? throw new DomainException(ErrorCodes.Conflict, "No encounters are available at this location.");
            }

            var standalone = request.RulesVersion == 2 && request.LocationId == null;
            var deckName = standalone ? $"Arena class {character.ClassId}" : "Arena starter";
            var deck = store.Decks.FirstOrDefault(deck => deck.CharacterId == character.Id && deck.Name == deckName);
            if (deck is null)
            {
                var definitions = EnsureStarterCatalog(standalone ? character.ClassId : 0);
                deck = new Deck
                {
                    Id = store.GetNextDeckId(), CharacterId = character.Id, Name = deckName,
                    Cards = definitions.SelectMany(card => Enumerable.Repeat(card, 4)).ToList()
                };
                store.Decks.Add(deck);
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
                    if (owned.Quantity < 4) owned.AddCopies(4 - owned.Quantity);
                }
            }
            if (request.LocationId.HasValue || request.RulesVersion == 1) character.CurrentHealth = character.MaxHealth;
            if (enemyId is int selectedEnemy && request.LocationId is int locationId)
                return await battles.StartLocationEncounterBattleAsync(new StartLocationEncounterBattleRequestDto
                {
                    GameSessionId = session.Id, DeckId = deck.Id, EnemyId = selectedEnemy,
                    LocationId = (LocationId)locationId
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

    private IReadOnlyList<Card> EnsureStarterCatalog(int classId)
    {
        // Playable introductory content using existing effect rules; equipment
        // catalog prices and passive descriptions are not combat energy costs.
        var common = new[]
        {
            Starter(10001, "Quick Strike", EffectType.Damage, 8, 1, TargetType.SingleEnemy, "Deal damage to the opponent."),
            Starter(10002, "Heavy Strike", EffectType.Damage, 14, 3, TargetType.SingleEnemy, "A powerful attack costing three energy."),
            Starter(10003, "Heal", EffectType.Healing, 6, 2, TargetType.Self, "Restore up to six health."),
            Starter(10004, "Shield", EffectType.Protect, 7, 1, TargetType.Self, "Gain seven block."),
            Starter(10005, "Strength", EffectType.Strength, 2, 1, TargetType.Self, "Gain two Strength for two turn boundaries.")
        };
        Card Attack(int id, string name, int damage, int cost) =>
            Starter(id, name, EffectType.Damage, damage, cost, TargetType.SingleEnemy, $"Deal {damage} base damage.");
        Card[] definitions = classId switch
        {
            1 => [Attack(10011, "Radiant Bolt", 8, 1), Attack(10012, "Smite", 12, 2), common[2], common[3],
                Starter(10013, "Renew", EffectType.Healing, 4, 1, TargetType.Self, "Recover 4 HP.")],
            3 => [Attack(10031, "Spark", 8, 1), Attack(10032, "Fireball", 15, 3), common[3],
                Starter(10033, "Ignite", EffectType.StatusEffect, 2, 2, TargetType.SingleEnemy, "Burn for 2 damage twice."),
                Starter(10034, "Frost", EffectType.Weak, 2, 1, TargetType.SingleEnemy, "Weaken two enemy turns.")],
            4 => [Attack(10041, "Dissonance", 8, 1), Attack(10042, "Crescendo", 12, 2), common[2],
                Starter(10043, "Inspire", EffectType.Strength, 4, 1, TargetType.Self, "Boost checks and damage by 2."),
                Starter(10044, "Taunt", EffectType.Vulnerable, 3, 1, TargetType.SingleEnemy, "Hits deal 3 extra damage.")],
            _ => common
        };
        foreach (var definition in definitions)
            if (!store.Cards.Any(card => card.Id == definition.Id)) store.Cards.Add(definition);
        return definitions;
    }

    private static Card Starter(int id, string name, EffectType effect, int magnitude, int cost, TargetType target, string description) => new()
    {
        Id = id, Name = name, Description = description, BaseDamage = magnitude,
        ActiveEffect = effect == EffectType.StatusEffect ? "Burn" : string.Empty,
        BaseCost = cost, EffectType = effect, TargetType = target, RequiredLevel = 1,
        Rarity = CardRarity.Common, CardType = CardType.Weapon
    };
}
