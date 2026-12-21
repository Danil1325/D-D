using DnDGame.Domain.Engine.Battle;
using DnDGame.Domain.Engine.Deck;
using DnDGame.Domain.Engine.Effects;
using DnDGame.Domain.Engine.Enums;
using DnDGame.Domain.Engine.Hand;
using DnDGame.Domain.Engine.Turn;
using Xunit;

namespace DnDGame.Tests.Engine.Turn;

public class TurnEngineTests
{
    private readonly ITurnEngine _turnEngine = new TurnEngine(
        new DeckEngineStub(),
        new HandEngineStub(),
        new EffectEngineStub());

    [Fact]
    public void PlayerTurnStartsCorrectly()
    {
        var battleState = CreateBattleState();

        var result = _turnEngine.StartPlayerTurn(battleState);

        Assert.True(result.Success);
        Assert.Equal(TurnType.Player, battleState.CurrentTurn);
        Assert.Equal(BattleStatus.PlayerTurn, battleState.BattleStatus);
    }

    [Fact]
    public void EnemyTurnStartsCorrectly()
    {
        var battleState = CreateBattleState();

        var result = _turnEngine.StartEnemyTurn(battleState);

        Assert.True(result.Success);
        Assert.Equal(TurnType.Enemy, battleState.CurrentTurn);
        Assert.Equal(BattleStatus.EnemyTurn, battleState.BattleStatus);
    }

    [Fact]
    public void TurnNumberIncreasesCorrectly()
    {
        var battleState = CreateBattleState(turnNumber: 1);

        var enemyTurn = _turnEngine.EndPlayerTurn(battleState);
        var nextPlayerTurn = _turnEngine.EndEnemyTurn(battleState);

        Assert.True(enemyTurn.Success);
        Assert.True(nextPlayerTurn.Success);
        Assert.Equal(2, battleState.TurnNumber);
    }

    [Fact]
    public void StartPlayerTurnResetsEnergy()
    {
        var battleState = CreateBattleState(playerEnergy: 1, playerMaxEnergy: 3);

        var result = _turnEngine.StartPlayerTurn(battleState);

        Assert.True(result.Success);
        Assert.Equal(3, battleState.PlayerEnergy);
    }

    [Fact]
    public void EndPlayerTurnChangesCurrentTurnToEnemy()
    {
        var battleState = CreateBattleState();

        var result = _turnEngine.EndPlayerTurn(battleState);

        Assert.True(result.Success);
        Assert.Equal(TurnType.Enemy, battleState.CurrentTurn);
    }

    [Fact]
    public void TurnTransitionsUpdateBattleStatus()
    {
        var battleState = CreateBattleState();

        var enemyResult = _turnEngine.EndPlayerTurn(battleState);
        var playerResult = _turnEngine.EndEnemyTurn(battleState);

        Assert.True(enemyResult.Success);
        Assert.Equal(BattleStatus.EnemyTurn, enemyResult.Data!.BattleStatus);
        Assert.True(playerResult.Success);
        Assert.Equal(BattleStatus.PlayerTurn, playerResult.Data!.BattleStatus);
    }

    [Fact]
    public void LethalPoisonPreventsDrawAndEnergyRefresh()
    {
        var state = CreateBattleState(playerEnergy: 1);
        state.ActiveEffects.Add(new PoisonEffect(10, 1, EffectTarget.Player));
        state.DrawPile.Add(new DnDGame.Domain.Entities.Cards.CardInstance());
        var engine = new TurnEngine(new DeckEngine(), new HandEngine(), new EffectEngine());
        engine.StartPlayerTurn(state);
        Assert.Equal(0, state.PlayerHealth);
        Assert.Equal(1, state.PlayerEnergy);
        Assert.Empty(state.Hand);
        Assert.Empty(state.ActiveEffects);
    }

    private static BattleState CreateBattleState(
        int turnNumber = 1,
        int playerEnergy = 0,
        int playerMaxEnergy = 3)
    {
        return new BattleState
        {
            PlayerHealth = 10,
            EnemyHealth = 10,
            TurnNumber = turnNumber,
            CurrentTurn = TurnType.Player,
            BattleStatus = BattleStatus.PlayerTurn,
            PlayerEnergy = playerEnergy,
            PlayerMaxEnergy = playerMaxEnergy
        };
    }

    private sealed class DeckEngineStub : IDeckEngine
    {
        public void DrawCardsForPlayerTurn(BattleState battleState)
        {
        }
    }

    private sealed class HandEngineStub : IHandEngine
    {
        public void DiscardHand(BattleState battleState)
        {
        }
    }

    private sealed class EffectEngineStub : IEffectEngine
    {
        public void ApplyStartOfTurnEffects(BattleState battleState, TurnType turn)
        {
        }

        public void ApplyEndOfTurnEffects(BattleState battleState, TurnType turn)
        {
        }
    }
}
