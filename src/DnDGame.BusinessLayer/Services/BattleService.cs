using DnDGame.BusinessLayer.Common.Errors;
using DnDGame.BusinessLayer.Common.Exceptions;
using DnDGame.BusinessLayer.Dtos.Battles;
using DnDGame.BusinessLayer.Engines.Interfaces;
using DnDGame.BusinessLayer.Models;
using DnDGame.BusinessLayer.Repositories.Interfaces;
using DnDGame.BusinessLayer.Services.Interfaces;
using DnDGame.BusinessLayer.Validation;
using DnDGame.Domain.Configuration;
using DnDGame.Domain.Engine.Battle;
using DnDGame.Domain.Engine.Common;
using DnDGame.Domain.Engine.Enums;
using DnDGame.Domain.Engine.Dice;
using DnDGame.Domain.Engine.Models;
using DnDGame.Domain.Entities.Characters;
using DnDGame.Domain.Entities.Cards;
using DnDGame.Domain.Entities.Enemies;
using DnDGame.Domain.Entities.Game;
using DnDGame.Domain.Enums;
using LocationId = DnDGame.Domain.Entities.Locations.LocationId;

namespace DnDGame.BusinessLayer.Services;

public class BattleService : IBattleService
{
    private readonly IBattleRepository _battleRepository;
    private readonly IBattleDeckRepository _battleDeckRepository;
    private readonly IGameSessionRepository _gameSessionRepository;
    private readonly IStoryNodeRepository _storyNodeRepository;
    private readonly ICharacterRepository _characterRepository;
    private readonly IEnemyRepository _enemyRepository;
    private readonly IDeckRepository _deckRepository;
    private readonly IDeckEngine _deckEngine;
    private readonly IBattleEngine _battleEngine;
    private readonly PlayRules _playRules;
    private readonly ICurrentPlayerService _currentPlayerService;
    private readonly ICombatExperienceCalculator _combatExperienceCalculator;
    private readonly ILocationEncounterService _locationEncounterService;
    private readonly IAchievementService _achievementService;
    private readonly IDiceEngine _diceEngine;
    private readonly ISkillService? _skills;
    private static readonly SemaphoreSlim[] BattleActionLocks = Enumerable.Range(0, 64)
        .Select(_ => new SemaphoreSlim(1, 1)).ToArray();

    public BattleService(
        IBattleRepository battleRepository,
        IBattleDeckRepository battleDeckRepository,
        IGameSessionRepository gameSessionRepository,
        IStoryNodeRepository storyNodeRepository,
        ICharacterRepository characterRepository,
        IEnemyRepository enemyRepository,
        IDeckRepository deckRepository,
        IDeckEngine deckEngine,
        IBattleEngine battleEngine,
        PlayRules playRules,
        ICurrentPlayerService currentPlayerService,
        ICombatExperienceCalculator combatExperienceCalculator,
        ILocationEncounterService locationEncounterService,
        IAchievementService achievementService,
        IDiceEngine? diceEngine = null, ISkillService? skills = null)
    {
        _battleRepository = battleRepository;
        _battleDeckRepository = battleDeckRepository;
        _gameSessionRepository = gameSessionRepository;
        _storyNodeRepository = storyNodeRepository;
        _characterRepository = characterRepository;
        _enemyRepository = enemyRepository;
        _deckRepository = deckRepository;
        _deckEngine = deckEngine;
        _battleEngine = battleEngine;
        _playRules = playRules;
        _currentPlayerService = currentPlayerService;
        _combatExperienceCalculator = combatExperienceCalculator;
        _locationEncounterService = locationEncounterService;
        _achievementService = achievementService;
        _skills = skills;
        _diceEngine = diceEngine ?? new DiceEngine(new CryptographicRandomNumberSource());
    }

    public async Task<BattleStateDto> StartBattleAsync(StartBattleRequestDto request)
    {
        ArgumentNullException.ThrowIfNull(request);
        RequirePositiveId(request.GameSessionId, "gameSessionId");
        RequirePositiveId(request.DeckId, "deckId");

        var currentPlayerId = _currentPlayerService.GetCurrentPlayerId();

        var session = await _gameSessionRepository.GetByIdAsync(request.GameSessionId);
        if (session is null || session.CharacterId != currentPlayerId)
        {
            throw new DomainException(ErrorCodes.NotFound, $"Game session {request.GameSessionId} was not found.");
        }

        var existingActiveBattle = await _battleRepository.GetActiveByGameSessionIdAsync(session.Id);
        if (existingActiveBattle is not null)
        {
            throw new DomainException(ErrorCodes.Conflict, "This game session already has a battle in progress.");
        }

        var wave = session.IsArenaSession && request.TwoDice ? session.ExperienceRewardedBattleIds.Count : 0;
        var enemyId = session.IsArenaSession ? ArenaActor.Opponent(session.ArenaLocationId, wave)
            : (await _storyNodeRepository.GetByIdAsync(session.CurrentNodeId))?.EnemyId;
        if (enemyId is null)
        {
            throw new DomainException(ErrorCodes.Conflict, "The current story node has no combat encounter.");
        }

        var enemy = await _enemyRepository.GetByIdAsync(enemyId.Value);
        if (enemy is null)
        {
            throw new DomainException(ErrorCodes.NotFound, $"Enemy {enemyId} was not found.");
        }

        var player = await _characterRepository.GetByIdAsync(currentPlayerId);
        if (player is null)
        {
            throw new DomainException(ErrorCodes.NotFound, $"Character {currentPlayerId} was not found.");
        }

        var deck = await _deckRepository.GetByIdAsync(request.DeckId);
        if (deck is null || deck.CharacterId != currentPlayerId)
        {
            throw new DomainException(ErrorCodes.NotFound, $"Deck {request.DeckId} was not found.");
        }

        if (session.IsArenaSession && request.TwoDice) enemy = enemy.ForArena(wave);
        var (createdBattle, createdBattleDeck) = await CreateBattleAsync(session, player, enemy, deck, locationId: null, twoDice: session.IsArenaSession && request.TwoDice);
        return BattleStateDto.FromDomain(createdBattle, createdBattleDeck, enemy.Health, enemy.Name, player);
    }

    public async Task<BattleStateDto> StartLocationEncounterBattleAsync(StartLocationEncounterBattleRequestDto request)
    {
        ArgumentNullException.ThrowIfNull(request);
        RequirePositiveId(request.GameSessionId, "gameSessionId");
        RequirePositiveId(request.DeckId, "deckId");
        RequirePositiveId(request.EnemyId, "enemyId");

        var currentPlayerId = _currentPlayerService.GetCurrentPlayerId();

        var session = await _gameSessionRepository.GetByIdAsync(request.GameSessionId);
        if (session is null || session.CharacterId != currentPlayerId)
        {
            throw new DomainException(ErrorCodes.NotFound, $"Game session {request.GameSessionId} was not found.");
        }

        var existingActiveBattle = await _battleRepository.GetActiveByGameSessionIdAsync(session.Id);
        if (existingActiveBattle is not null)
        {
            throw new DomainException(ErrorCodes.Conflict, "This game session already has a battle in progress.");
        }

        // Re-validate against ILocationEncounterService's own filtering rather than
        // duplicating it — only an EnemyId it currently offers may be fought,
        // regardless of what the client claims.
        var selection = await _locationEncounterService.GetAvailableEncountersAsync(
            new EncounterSelectionContext(request.LocationId, session.Id, request.SubLocation, request.IgnoreLevelRequirement));
        if (!selection.AvailableEncounters.Any(option => option.EnemyId == request.EnemyId))
        {
            throw new DomainException(
                ErrorCodes.Conflict,
                $"Enemy {request.EnemyId} is not currently an available encounter at this location.");
        }

        var enemy = await _enemyRepository.GetByIdAsync(request.EnemyId);
        if (enemy is null)
        {
            throw new DomainException(ErrorCodes.NotFound, $"Enemy {request.EnemyId} was not found.");
        }

        var player = await _characterRepository.GetByIdAsync(currentPlayerId);
        if (player is null)
        {
            throw new DomainException(ErrorCodes.NotFound, $"Character {currentPlayerId} was not found.");
        }

        var deck = await _deckRepository.GetByIdAsync(request.DeckId);
        if (deck is null || deck.CharacterId != currentPlayerId)
        {
            throw new DomainException(ErrorCodes.NotFound, $"Deck {request.DeckId} was not found.");
        }

        var (createdBattle, createdBattleDeck) = await CreateBattleAsync(session, player, enemy, deck, request.LocationId);
        return BattleStateDto.FromDomain(createdBattle, createdBattleDeck, enemy.Health, enemy.Name, player);
    }

    /// <summary>
    /// Shared by both start paths: resolves the deck into a battle, runs
    /// IBattleEngine.StartBattle, and persists the resulting Battle/BattleDeck.
    /// LocationId is null for the story-node path (StartBattleAsync) and set for
    /// the location-encounter path, so "already defeated" checks can be scoped
    /// correctly (see Battle.LocationId's remarks).
    /// </summary>
    private async Task<(Battle Battle, BattleDeck BattleDeck)> CreateBattleAsync(
        GameSession session, PlayerCharacter player, Enemy enemy, Deck deck, LocationId? locationId, bool twoDice = false)
    {
        var actor = twoDice ? ArenaActor.Snapshot(player) : null;
        if (actor != null && _skills != null)
        {
            var tree = await _skills.GetSkillTreeForCurrentPlayerAsync();
            actor = actor.WithSkills(tree.Skills.Where(skill => skill.IsUnlocked).Select(skill => skill.Category));
        }
        var battleDeck = _deckEngine.CreateBattleDeck(deck);

        // Health/block/turn-number/RewardsGranted are reset by IBattleEngine.StartBattle
        // itself (from BattleContext.Player/Enemy) — only seed what it doesn't own.
        var initialState = new BattleState
        {
            Arena = actor,
            PlayerEnergy = _playRules.MaxEnergyPerTurn,
            PlayerMaxEnergy = _playRules.MaxEnergyPerTurn + (actor?.EnergyBonus ?? 0),
            Hand = battleDeck.Hand,
            DrawPile = battleDeck.DrawPile,
            DiscardPile = battleDeck.DiscardPile,
            ActiveEffects = new List<ActiveEffect>(),
            BattleLog = new List<BattleLogEntry>()
        };

        var context = new BattleContext(player, enemy, initialState);
        var result = _battleEngine.StartBattle(context);
        if (!result.Success || result.Data is null)
        {
            throw new DomainException(result.ErrorCode ?? EngineErrorCodes.InvalidAction, result.Message);
        }

        var finalState = ResolveEnemyTurn(player, enemy, result.Data);

        var battle = new Battle
        {
            GameSessionId = session.Id,
            EnemyId = enemy.Id,
            Wave = twoDice ? session.ExperienceRewardedBattleIds.Count : 0,
            ArenaLocationId = session.ArenaLocationId,
            LocationId = locationId,
            StartedAt = DateTime.UtcNow
        };
        ApplyState(battle, finalState);
        var createdBattle = await _battleRepository.AddAsync(battle);

        battleDeck.BattleId = createdBattle.Id;
        ApplyState(battleDeck, finalState);
        var createdBattleDeck = await _battleDeckRepository.AddAsync(battleDeck);
        await AwardCombatExperienceAsync(createdBattle, player, enemy);
        await _battleRepository.UpdateAsync(createdBattle);

        return (createdBattle, createdBattleDeck);
    }

    public async Task<BattleStateDto> GetBattleStateAsync(int battleId)
    {
        var (battle, battleDeck, player, enemy) = await LoadBattleAsync(battleId);
        return BattleStateDto.FromDomain(battle, battleDeck, enemy.Health, enemy.Name, player);
    }

    public Task<BattleStateDto> RollCombatDiceAsync(int battleId, RollCombatDiceRequest request) =>
        ExecuteBattleActionAsync(battleId, async () =>
        {
            ArgumentNullException.ThrowIfNull(request);
            var (battle, battleDeck, player, enemy) = await LoadBattleAsync(battleId);
            if (request.Keep is not { Length: 3 } || request.Keep.All(keep => keep))
                throw new DomainException(ErrorCodes.ValidationError, "Choose which of the three dice to keep and roll at least one.");
            if (battle.Arena != null || battle.Status != GameSessionStatus.InProgress || battle.CurrentTurn != TurnType.Player ||
                battle.DiceConsumed || battle.DiceRollsRemaining <= 0)
                throw new DomainException(ErrorCodes.Conflict, "Dice cannot be rolled now.");

            var dice = battle.CombatDice.ToArray();
            if (request.Keep.Where((keep, index) => keep && dice[index] == 0).Any())
                throw new DomainException(ErrorCodes.ValidationError, "Roll the dice before keeping a die.");

            for (var index = 0; index < dice.Length; index++)
            {
                if (request.Keep[index]) continue;
                var roll = _diceEngine.Roll(DiceType.D6);
                if (!roll.Success || roll.Data is null)
                    throw new DomainException(roll.ErrorCode ?? EngineErrorCodes.InvalidDice, roll.Message);
                dice[index] = roll.Data.BaseRoll;
            }

            battle.CombatDice = dice;
            battle.DiceRollsRemaining--;
            await _battleRepository.UpdateAsync(battle);
            return BattleStateDto.FromDomain(battle, battleDeck, enemy.Health, enemy.Name, player);
        });

    public Task<BattleStateDto> PlayCardAsync(int battleId, PlayCardRequestDto request) =>
        ExecuteBattleActionAsync(battleId, () => PlayCardCoreAsync(battleId, request));

    private async Task<BattleStateDto> PlayCardCoreAsync(int battleId, PlayCardRequestDto request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var (battle, battleDeck, player, enemy) = await LoadBattleAsync(battleId);

        // Looking up the card is just id resolution — whether it's legal to play
        // (in hand, affordable, valid turn, etc.) is IBattleEngine's call, not ours.
        // A missing card is passed through as null and left for the engine to reject.
        var card = battleDeck.Hand.FirstOrDefault(c => c.InstanceId == request.CardInstanceId);

        if (battle.Status == GameSessionStatus.Abandoned)
            throw new DomainException(ErrorCodes.Conflict, "An abandoned battle cannot be resumed.");

        var state = BuildState(battle, battleDeck, enemy);
        var context = new BattleContext(player, enemy, state);

        var diceBonus = 0;
        var dieIndex = -1;
        if (request.UseDice)
        {
            if (battle.Arena != null) throw new DomainException(ErrorCodes.Conflict, "Attack checks are automatic.");
            dieIndex = BattleStateDto.DieIndexFor(card?.Card.EffectType);
            if (dieIndex < 0 || battle.CombatDice[dieIndex] == 0)
                throw new DomainException(ErrorCodes.Conflict, "A matching dice bonus is not available.");
            diceBonus = battle.CombatDice[dieIndex];
        }

        DnDGame.Domain.Engine.Common.EngineResult<BattleState> result;
        if (card is not null) card.TemporaryDamageModifier += diceBonus;
        try
        {
            result = _battleEngine.PlayCard(context, card);
        }
        finally
        {
            if (card is not null) card.TemporaryDamageModifier -= diceBonus;
        }
        if (!result.Success || result.Data is null)
        {
            throw new DomainException(result.ErrorCode ?? EngineErrorCodes.InvalidAction, result.Message);
        }

        if (diceBonus > 0)
        {
            // Only the used die is spent; the others stay available this turn.
            // Rolling locks once any bonus is spent, so a spent die cannot be re-rolled.
            var dice = battle.CombatDice.ToArray();
            dice[dieIndex] = 0;
            battle.CombatDice = dice;
            battle.DiceConsumed = true;
        }
        ApplyState(battle, result.Data);
        ApplyState(battleDeck, result.Data);
        await AwardCombatExperienceAsync(battle, player, enemy);
        await _battleRepository.UpdateAsync(battle);
        await _battleDeckRepository.UpdateAsync(battleDeck);

        return BattleStateDto.FromDomain(battle, battleDeck, enemy.Health, enemy.Name, player);
    }

    public Task<BattleStateDto> EndTurnAsync(int battleId) =>
        ExecuteBattleActionAsync(battleId, () => EndTurnCoreAsync(battleId));

    private async Task<BattleStateDto> EndTurnCoreAsync(int battleId)
    {
        var (battle, battleDeck, player, enemy) = await LoadBattleAsync(battleId);
        if (battle.Status == GameSessionStatus.Abandoned)
            throw new DomainException(ErrorCodes.Conflict, "An abandoned battle cannot be resumed.");

        var state = BuildState(battle, battleDeck, enemy);
        var context = new BattleContext(player, enemy, state);

        var endResult = _battleEngine.EndTurn(context);
        if (!endResult.Success || endResult.Data is null)
        {
            throw new DomainException(endResult.ErrorCode ?? EngineErrorCodes.InvalidAction, endResult.Message);
        }

        var finalState = ResolveEnemyTurn(player, enemy, endResult.Data);
        if (finalState.TurnNumber != battle.CurrentRound)
        {
            battle.CombatDice = new int[3];
            battle.DiceRollsRemaining = 3;
            battle.DiceConsumed = false;
        }

        ApplyState(battle, finalState);
        ApplyState(battleDeck, finalState);
        await AwardCombatExperienceAsync(battle, player, enemy);
        await _battleRepository.UpdateAsync(battle);
        await _battleDeckRepository.UpdateAsync(battleDeck);

        return BattleStateDto.FromDomain(battle, battleDeck, enemy.Health, enemy.Name, player);
    }

    private BattleState ResolveEnemyTurn(PlayerCharacter player, Enemy enemy, BattleState state)
    {
        if (state.BattleStatus != BattleStatus.EnemyTurn) return state;

        var result = _battleEngine.ExecuteEnemyTurn(new BattleContext(player, enemy, state));
        if (!result.Success || result.Data is null)
            throw new DomainException(result.ErrorCode ?? EngineErrorCodes.InvalidAction, result.Message);
        return result.Data;
    }

    private static async Task<BattleStateDto> ExecuteBattleActionAsync(
        int battleId, Func<Task<BattleStateDto>> action)
    {
        RequirePositiveId(battleId, "battleId");
        var gate = BattleActionLocks[battleId % BattleActionLocks.Length];
        await gate.WaitAsync();
        try
        {
            return await action();
        }
        finally
        {
            gate.Release();
        }
    }

    public async Task<IReadOnlyList<BattleLogEntryDto>> GetBattleLogAsync(int battleId)
    {
        var (battle, _, _, _) = await LoadBattleAsync(battleId);
        return battle.BattleLog.Select(BattleLogEntryDto.FromDomain).ToList();
    }

    private async Task<(Battle Battle, BattleDeck BattleDeck, PlayerCharacter Player, Enemy Enemy)> LoadBattleAsync(int battleId)
    {
        RequirePositiveId(battleId, "battleId");

        var currentPlayerId = _currentPlayerService.GetCurrentPlayerId();

        var battle = await _battleRepository.GetByIdAsync(battleId);
        if (battle is null)
        {
            throw new DomainException(ErrorCodes.NotFound, $"Battle {battleId} was not found.");
        }

        var session = await _gameSessionRepository.GetByIdAsync(battle.GameSessionId);
        if (session is null || session.CharacterId != currentPlayerId)
        {
            // Deliberately the same NOT_FOUND as "doesn't exist" — same convention
            // as DeckService.GetOwnedDeckOrThrowAsync — so ownership isn't leaked.
            throw new DomainException(ErrorCodes.NotFound, $"Battle {battleId} was not found.");
        }

        var battleDeck = await _battleDeckRepository.GetByBattleIdAsync(battleId);
        if (battleDeck is null)
        {
            throw new DomainException(ErrorCodes.NotFound, $"Battle {battleId} has no battle deck.");
        }

        var player = await _characterRepository.GetByIdAsync(session.CharacterId);
        if (player is null)
        {
            throw new DomainException(ErrorCodes.NotFound, $"Character {session.CharacterId} was not found.");
        }

        var enemy = await _enemyRepository.GetByIdAsync(battle.EnemyId);
        if (enemy is null)
        {
            throw new DomainException(ErrorCodes.NotFound, $"Enemy {battle.EnemyId} was not found.");
        }

        if (battle.Arena != null) enemy = enemy.ForArena(battle.Wave);
        return (battle, battleDeck, player, enemy);
    }

    private async Task AwardCombatExperienceAsync(Battle battle, PlayerCharacter player, Enemy enemy)
    {
        if (battle.Status != GameSessionStatus.Victory)
            return;

        // RewardsGranted flips to true exactly once — on the action that wins the
        // battle — and every later evaluation of the same battle skips this, so the
        // victory achievement event fires once per battle, never per re-evaluation.
        if (!battle.RewardsGranted)
        {
            await _achievementService.RegisterBattleVictoryAsync(player.Id, battle.Id);
        }

        var session = await _gameSessionRepository.GetByIdAsync(battle.GameSessionId);
        if (session is null)
            throw new DomainException(ErrorCodes.NotFound, "The battle session was not found.");

        var previousLevel = player.Level;
        var reward = _combatExperienceCalculator.CalculateAndAward(battle, enemy, session, player);
        if (reward.WasGranted && battle.Arena != null)
        {
            battle.XpReward = reward.ExperienceGained;
            battle.LevelUp = player.Level > previousLevel;
            battle.GoldReward = 50 + Math.Min(battle.Wave, 10) * 5;
            player.Gold += battle.GoldReward;
            var deck = await _battleDeckRepository.GetByBattleIdAsync(battle.Id);
            if (deck?.Deck != null)
            {
                var attacks = deck.Deck.Cards.Where(card => card.EffectType == EffectType.Damage)
                    .OrderBy(card => card.BaseDamage).ToList();
                if (attacks.Count > 0)
                {
                    var original = attacks[0];
                    // Clone keeps rarity, class, effects and lore; only the upgrade fields change.
                    var upgrade = original.Clone();
                    upgrade.Name = original.Name.TrimEnd('+') + "+";
                    upgrade.BaseDamage = original.BaseDamage + 1;
                    upgrade.Description = $"Deal {upgrade.BaseDamage} base damage.";
                    deck.Deck.Cards.Remove(original);
                    deck.Deck.Cards.Add(upgrade);
                    battle.CardReward = upgrade.Name;
                    await _deckRepository.UpdateAsync(deck.Deck);
                }
            }
        }
        if (reward.WasGranted || reward.RepeatedSummon)
        {
            await _characterRepository.UpdateAsync(player);
            await _gameSessionRepository.UpdateAsync(session);
        }
    }

    private static BattleState BuildState(Battle battle, BattleDeck battleDeck, Enemy enemy) => new()
    {
        FirstTurn = battle.FirstTurn,
        LastCheck = battle.LastCheck,
        Arena = battle.Arena,
        PlayerHealth = battle.PlayerCurrentHealth,
        PlayerMaxHealth = battle.PlayerMaxHealth,
        PlayerEnergy = battle.CurrentPlayerEnergy,
        PlayerMaxEnergy = battle.MaxPlayerEnergyPerTurn,
        PlayerBlock = battleDeck.CurrentBlock,
        EnemyHealth = battle.EnemyCurrentHealth,
        EnemyMaxHealth = enemy.Health,
        EnemyBlock = battle.EnemyBlock,
        TurnNumber = battle.CurrentRound,
        CurrentTurn = battle.CurrentTurn,
        BattleStatus = ToEngineBattleStatus(battle.Status, battle.CurrentTurn),
        Hand = battleDeck.Hand,
        DrawPile = battleDeck.DrawPile,
        DiscardPile = battleDeck.DiscardPile,
        ActiveEffects = battle.ActiveEffects,
        BattleLog = battle.BattleLog,
        RewardsGranted = battle.RewardsGranted
    };

    private static void ApplyState(Battle battle, BattleState state)
    {
        battle.FirstTurn = state.FirstTurn;
        battle.LastCheck = state.LastCheck;
        battle.Arena = state.Arena;
        battle.PlayerCurrentHealth = state.PlayerHealth;
        battle.PlayerMaxHealth = state.PlayerMaxHealth;
        battle.CurrentPlayerEnergy = state.PlayerEnergy;
        battle.MaxPlayerEnergyPerTurn = state.PlayerMaxEnergy;
        battle.EnemyCurrentHealth = state.EnemyHealth;
        battle.EnemyBlock = state.EnemyBlock;
        battle.CurrentRound = state.TurnNumber;
        battle.RewardsGranted = state.RewardsGranted;
        battle.ActiveEffects = state.ActiveEffects;
        battle.BattleLog = state.BattleLog;

        ApplyBattleStatus(battle, state.BattleStatus);
        if (battle.Status != GameSessionStatus.InProgress)
        {
            battle.CompletedAt ??= DateTime.UtcNow;
        }
    }

    private static void ApplyState(BattleDeck battleDeck, BattleState state)
    {
        battleDeck.Hand = state.Hand;
        battleDeck.DrawPile = state.DrawPile;
        battleDeck.DiscardPile = state.DiscardPile;
        battleDeck.CurrentBlock = state.PlayerBlock;
    }

    /// <summary>
    /// Battle.Status (GameSessionStatus) tracks the terminal outcome; Battle.CurrentTurn
    /// (TurnType) tracks turn ownership. BattleState.BattleStatus (Engine.Enums.BattleStatus)
    /// conflates both into one enum, so composing/decomposing it is this boundary's job.
    /// </summary>
    private static BattleStatus ToEngineBattleStatus(GameSessionStatus status, TurnType currentTurn) => status switch
    {
        GameSessionStatus.Victory => BattleStatus.Victory,
        GameSessionStatus.Defeat => BattleStatus.Defeat,
        _ => currentTurn == TurnType.Player ? BattleStatus.PlayerTurn : BattleStatus.EnemyTurn
    };

    private static void ApplyBattleStatus(Battle battle, BattleStatus engineStatus)
    {
        switch (engineStatus)
        {
            case BattleStatus.Victory:
                battle.Status = GameSessionStatus.Victory;
                break;
            case BattleStatus.Defeat:
                battle.Status = GameSessionStatus.Defeat;
                break;
            case BattleStatus.PlayerTurn:
                battle.Status = GameSessionStatus.InProgress;
                battle.CurrentTurn = TurnType.Player;
                break;
            case BattleStatus.EnemyTurn:
                battle.Status = GameSessionStatus.InProgress;
                battle.CurrentTurn = TurnType.Enemy;
                break;
        }
    }

    private static void RequirePositiveId(int id, string fieldName)
    {
        var validation = RequestValidationHelpers.RequirePositiveId(id, fieldName);
        if (!validation.IsValid)
        {
            throw new DomainException(ErrorCodes.ValidationError, string.Join(" ", validation.Errors));
        }
    }
}
