using DnDGame.Domain.Engine.Enums;
using DnDGame.Domain.Engine.Battle;
using DnDGame.Domain.Entities.Characters;
using DnDGame.Domain.Entities.Game;
using DnDGame.Domain.Enums;

namespace DnDGame.BusinessLayer.Dtos.Battles;

/// <summary>
/// Response shape for GET /api/battle/{battleId} and the mutating battle
/// endpoints. Assembled from both Battle and its BattleDeck, since the two
/// together hold everything BattleState tracks (see docs/ARCHITECTURE.md §15).
/// DrawPile/DiscardPile are exposed only as counts, not contents — deck order
/// shouldn't be visible to the client, same spirit as the Card feature's
/// visibility rules.
/// </summary>
public class BattleStateDto
{
    public record CardAction(Guid CardInstanceId, bool CanPlay, int? Difficulty, bool UsesLegacyDice);
    public record HeroInfo(string Name, int RaceId, int ClassId, int Level, int Xp, int Gold, int SkillPoints,
        int Strength, int Dexterity, int Intelligence, int Charisma);
    public HeroInfo? Hero { get; init; }
    public int EnemyId { get; init; }
    public int?[] Equipment { get; init; } = [];
    public int GoldReward { get; init; }
    public int XpReward { get; init; }
    public string? CardReward { get; init; }
    public bool LevelUp { get; init; }
    public int RulesVersion { get; init; }
    public DiceCheck? LastCheck { get; init; }
    public bool CanEndTurn { get; init; }
    public bool CanRollDice { get; init; }
    public IReadOnlyList<CardAction> AvailableActions { get; init; } = [];

    private static bool CanAct(Battle battle) =>
        battle.Status == GameSessionStatus.InProgress && battle.CurrentTurn == TurnType.Player;

    public int Id { get; init; }
    public int GameSessionId { get; init; }
    public int? ArenaLocationId { get; init; }
    public int? LocationId { get; init; }
    public GameSessionStatus Status { get; init; }
    public TurnType CurrentTurn { get; init; }
    public int CurrentRound { get; init; }

    public int PlayerCurrentHealth { get; init; }
    public int PlayerMaxHealth { get; init; }
    public int PlayerCurrentEnergy { get; init; }
    public int PlayerMaxEnergyPerTurn { get; init; }
    public int PlayerBlock { get; init; }

    public string EnemyName { get; init; } = string.Empty;
    public int EnemyCurrentHealth { get; init; }
    public int EnemyMaxHealth { get; init; }
    public int EnemyBlock { get; init; }

    public IReadOnlyList<CardInstanceDto> Hand { get; init; } = Array.Empty<CardInstanceDto>();
    public int DrawPileCount { get; init; }
    public int DiscardPileCount { get; init; }

    public IReadOnlyList<ActiveEffectDto> ActiveEffects { get; init; } = Array.Empty<ActiveEffectDto>();

    public IReadOnlyList<int> CombatDice { get; init; } = Array.Empty<int>();
    public int DiceRollsRemaining { get; init; }
    public bool DiceConsumed { get; init; }
    public bool RewardsGranted { get; init; }

    /// <summary>
    /// Enemy max health is not persisted on Battle (only current health is — see
    /// docs/ARCHITECTURE.md §15), so callers resolve it separately (e.g. from the
    /// Enemy repository) and pass it in.
    /// </summary>
    public static BattleStateDto FromDomain(Battle battle, BattleDeck battleDeck, int enemyMaxHealth, string enemyName, PlayerCharacter? player = null) => new()
    {
        Hero = player == null ? null : new(player.Name, player.RaceId, player.ClassId, player.Level, player.CurrentXp,
            player.Gold, player.SkillPoints, player.Strength, player.Dexterity, player.Intelligence, player.Charisma),
        Equipment = battle.Equipment.ToArray(),
        EnemyId = battle.EnemyId,
        GoldReward = battle.GoldReward,
        XpReward = battle.XpReward,
        CardReward = battle.CardReward,
        LevelUp = battle.LevelUp,
        RulesVersion = battle.Arena == null ? 1 : 2,
        LastCheck = battle.LastCheck,
        CanEndTurn = CanAct(battle),
        CanRollDice = CanAct(battle) && battle.Arena == null && !battle.DiceConsumed && battle.DiceRollsRemaining > 0,
        AvailableActions = battleDeck.Hand.Select(card => new CardAction(card.InstanceId,
            CanAct(battle) && card.GetEffectiveCost() <= battle.CurrentPlayerEnergy,
            battle.Arena != null && card.Card.EffectType == EffectType.Damage ? ArenaActor.Difficulty : null,
            battle.Arena == null && DieIndexFor(card.Card.EffectType) is var die && die >= 0
                && battle.CombatDice[die] > 0)).ToArray(),
        Id = battle.Id,
        GameSessionId = battle.GameSessionId,
        ArenaLocationId = battle.ArenaLocationId,
        LocationId = (int?)battle.LocationId,
        Status = battle.Status,
        CurrentTurn = battle.CurrentTurn,
        CurrentRound = battle.CurrentRound,

        PlayerCurrentHealth = battle.PlayerCurrentHealth,
        PlayerMaxHealth = battle.PlayerMaxHealth,
        PlayerCurrentEnergy = battle.CurrentPlayerEnergy,
        PlayerMaxEnergyPerTurn = battle.MaxPlayerEnergyPerTurn,
        PlayerBlock = battleDeck.CurrentBlock,

        EnemyName = enemyName,
        EnemyCurrentHealth = battle.EnemyCurrentHealth,
        EnemyMaxHealth = enemyMaxHealth,
        EnemyBlock = battle.EnemyBlock,

        Hand = battleDeck.Hand.Select(CardInstanceDto.FromDomain).ToList(),
        DrawPileCount = battleDeck.DrawPile.Count,
        DiscardPileCount = battleDeck.DiscardPile.Count,

        ActiveEffects = battle.ActiveEffects.Select(ActiveEffectDto.FromDomain).ToList(),

        CombatDice = battle.CombatDice.ToArray(),
        DiceRollsRemaining = battle.DiceRollsRemaining,
        DiceConsumed = battle.DiceConsumed,
        RewardsGranted = battle.RewardsGranted
    };

    /// <summary>Combat die that boosts a card: red damage (0), blue healing (1), green block (2); -1 if none.</summary>
    public static int DieIndexFor(EffectType? effectType) => effectType switch
    {
        EffectType.Damage => 0,
        EffectType.Healing => 1,
        EffectType.Protect => 2,
        _ => -1
    };
}
