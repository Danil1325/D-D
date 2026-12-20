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
            var account = store.Accounts.SingleOrDefault(account => account.Id == accountId)
                ?? throw new DomainException(ErrorCodes.NotFound, "Account was not found.");
            if (account.CharacterId is null)
                await characters.CreateAsync(accountId, new CreateCharacterRequestDto
                {
                    Name = account.Username, RaceId = request.RaceId, ClassId = request.ClassId
                });
            var character = store.Characters.Single(character => character.Id == account.CharacterId);
            var combatNode = store.StoryNodes.First(node => node.EnemyId.HasValue);
            if (request.EnemyId.HasValue && !request.LocationId.HasValue)
                throw new DomainException(ErrorCodes.ValidationError, "A location is required when selecting an enemy.");
            var session = request.LocationId.HasValue
                ? store.GameSessions.FirstOrDefault(session => session.CharacterId == character.Id &&
                    store.ScenarioProgresses.Any(progress => progress.GameSessionId == session.Id))
                : store.GameSessions.FirstOrDefault(session =>
                session.CharacterId == character.Id && session.IsArenaSession);
            if (session is null)
            {
                if (request.LocationId.HasValue)
                    throw new DomainException(ErrorCodes.NotFound, "Start the story before this encounter.");
                session = new GameSession
                {
                    Id = store.GetNextGameSessionId(), CharacterId = character.Id,
                    AdventureId = combatNode.AdventureId, CurrentNodeId = combatNode.Id,
                    StartedAt = DateTime.UtcNow,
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
            if (active is not null) return await battles.GetBattleStateAsync(active.Id);

            var enemyId = request.EnemyId;
            if (request.LocationId is int location && enemyId is null)
            {
                var available = await encounters.GetAvailableEncountersAsync(new EncounterSelectionContext((LocationId)location, session.Id));
                enemyId = available.AvailableEncounters.FirstOrDefault()?.EnemyId
                    ?? throw new DomainException(ErrorCodes.Conflict, "No encounters are available at this location.");
            }

            var deck = store.Decks.FirstOrDefault(deck => deck.CharacterId == character.Id && deck.Name == "Arena starter");
            if (deck is null)
            {
                var definitions = EnsureStarterCatalog();
                deck = new Deck
                {
                    Id = store.GetNextDeckId(), CharacterId = character.Id, Name = "Arena starter",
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
            character.CurrentHealth = character.MaxHealth;
            if (enemyId is int selectedEnemy && request.LocationId is int locationId)
                return await battles.StartLocationEncounterBattleAsync(new StartLocationEncounterBattleRequestDto
                {
                    GameSessionId = session.Id, DeckId = deck.Id, EnemyId = selectedEnemy,
                    LocationId = (LocationId)locationId
                });
            return await battles.StartBattleAsync(new StartBattleRequestDto { GameSessionId = session.Id, DeckId = deck.Id });
        }
        finally { StartGate.Release(); }
    }

    private IReadOnlyList<Card> EnsureStarterCatalog()
    {
        // Playable introductory content using existing effect rules; equipment
        // catalog prices and passive descriptions are not combat energy costs.
        var definitions = new[]
        {
            Starter(10001, "Quick Strike", EffectType.Damage, 8, 1, TargetType.SingleEnemy, "Deal damage to the opponent."),
            Starter(10002, "Heavy Strike", EffectType.Damage, 14, 3, TargetType.SingleEnemy, "A powerful attack costing three energy."),
            Starter(10003, "Heal", EffectType.Healing, 6, 2, TargetType.Self, "Restore up to six health."),
            Starter(10004, "Shield", EffectType.Protect, 7, 1, TargetType.Self, "Gain seven block."),
            Starter(10005, "Strength", EffectType.Strength, 2, 1, TargetType.Self, "Gain two Strength for two turn boundaries.")
        };
        foreach (var definition in definitions)
            if (!store.Cards.Any(card => card.Id == definition.Id)) store.Cards.Add(definition);
        return store.Cards.Where(card => definitions.Any(definition => definition.Id == card.Id)).ToList();
    }

    private static Card Starter(int id, string name, EffectType effect, int magnitude, int cost, TargetType target, string description) => new()
    {
        Id = id, Name = name, Description = description, BaseDamage = magnitude,
        BaseCost = cost, EffectType = effect, TargetType = target, RequiredLevel = 1,
        Rarity = CardRarity.Common, CardType = CardType.Weapon
    };
}
