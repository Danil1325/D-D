using ArenaService = DnDGame.API.Persistence.ArenaService;
using System.Security.Claims;
using DnDGame.API.CompositionRoot;
using DnDGame.BusinessLayer.Common.Exceptions;
using DnDGame.BusinessLayer.Dtos.Battles;
using DnDGame.BusinessLayer.Dtos.Characters;
using DnDGame.BusinessLayer.Services.Interfaces;
using DnDGame.Domain.Entities.Accounts;
using DnDGame.Domain.Engine.Battle;
using DnDGame.Domain.Engine.Common;
using DnDGame.Domain.Engine.Dice;
using DnDGame.Domain.Engine.Initiative;
using DnDGame.Domain.Enums;
using DnDGame.MockData;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace DnDGame.Tests.API;

public class ArenaIntegrationTests
{
    [Fact]
    public async Task NewGame_LinksAccountAndResolvesCurrentCharacter_WhenIdsDiffer()
    {
        using var provider = Build();
        using var scope = provider.CreateScope();
        var services = scope.ServiceProvider;
        var store = services.GetRequiredService<InMemoryGameDataStore>();
        var account = new Account { Id = 42, Username = "Hero" };
        store.Accounts.Add(account);
        SignIn(services, account.Id);
        try
        {
            var characters = services.GetRequiredService<ICharacterService>();
            var created = await characters.CreateNewGameAsync(new NewGameCharacterRequestDto
            {
                Name = "Hero", Race = (RaceType)1, ClassId = 2
            });
            Assert.NotEqual(account.Id, created.Id);
            Assert.Equal(created.Id, account.CharacterId);
            Assert.Equal(created.Id, (await characters.GetCurrentAsync()).Id);
            Assert.Equal(created.Id, (await services.GetRequiredService<IAchievementService>().GetOverviewForCurrentPlayerAsync()).PlayerId);
            await Assert.ThrowsAsync<DomainException>(() => characters.CreateNewGameAsync(new NewGameCharacterRequestDto
            {
                Name = "Other Hero", Race = (RaceType)1, ClassId = 2
            }));
        }
        finally { services.GetRequiredService<IHttpContextAccessor>().HttpContext = null; }
    }

    [Theory]
    [InlineData(1, 1, 7, "Smite")]
    [InlineData(2, 2, 19, "Heavy Strike")]
    [InlineData(3, 6, 1, "Fireball")]
    [InlineData(4, 7, 4, "Crescendo")]
    public async Task Arena_RestoresActiveBattleAndGear(int role, int location, int enemy, string card)
    {
        using var provider = Build();
        using var scope = provider.CreateScope();
        var services = scope.ServiceProvider;
        var store = services.GetRequiredService<InMemoryGameDataStore>();
        store.Accounts.Add(new Account { Id = 42, Username = "Hero" });
        SignIn(services, 42);
        var file = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json");
        try
        {
            var arena = services.GetRequiredService<ArenaService>();
            var state = await arena.StartAsync(42, new ArenaStartRequest
                { RulesVersion = 2, ClassId = role, ArenaLocationId = location });
            Assert.Equal(enemy, state.EnemyId);
            Assert.Single(arena.GetSaves(42));
            Assert.Empty(arena.GetSaves(43));
            var weapon = store.ShopItems.First(i => i.Category == ShopItemCategory.Weapons);
            await Assert.ThrowsAsync<DomainException>(() => arena.UseItemAsync(state.Id, weapon.Id));
            store.CharacterInventoryEntries.Add(new() { PlayerId = store.Characters.Single().Id, ShopItemId = weapon.Id, Quantity = 1 });
            await arena.UseItemAsync(state.Id, weapon.Id);
            var battle = store.Battles.Single();
            battle.ActiveEffects.Add(new DnDGame.Domain.Engine.Effects.BurnEffect(2, 2, DnDGame.Domain.Engine.Enums.EffectTarget.Enemy));
            var profiles = new JsonPlayerProfileStore(file);
            profiles.Save(store);
            using var restarted = Build();
            var restored = restarted.GetRequiredService<InMemoryGameDataStore>();
            profiles.Load(restored);
            var saved = restored.Battles.Single();
            Assert.Equal(2, saved.Arena!.WeaponBonus);
            Assert.Equal(2, saved.ActiveEffects.Single().Duration);
            Assert.Equal(battle.ActiveEffects.Single().EffectInstanceId, saved.ActiveEffects.Single().EffectInstanceId);
            Assert.Equal(battle.BattleLog.Last().Id, saved.BattleLog.Last().Id);
            var deck = restored.BattleDecks.Single();
            Assert.Contains(deck.Deck.Cards, c => c.Name == card);
            Assert.Equal(state.Hand.Select(c => c.InstanceId), deck.Hand.Select(c => c.InstanceId));
            Assert.True(restored.GetNextBattleId() > state.Id);
            using var reload = restarted.CreateScope();
            SignIn(reload.ServiceProvider, 42);
            var resumed = await reload.ServiceProvider.GetRequiredService<IBattleService>().EndTurnAsync(state.Id);
            Assert.True(resumed.EnemyCurrentHealth < state.EnemyCurrentHealth);
            Assert.Equal(state.Hero!.Name, resumed.Hero!.Name);
        }
        finally
        {
            File.Delete(file);
            services.GetRequiredService<IHttpContextAccessor>().HttpContext = null;
        }
    }

    [Fact]
    public async Task Arena_ConsumesOnlyUsefulPotions_AndRewardsOnce()
    {
        using var provider = Build();
        using var scope = provider.CreateScope();
        var services = scope.ServiceProvider;
        var store = services.GetRequiredService<InMemoryGameDataStore>();
        store.Accounts.Add(new Account { Id = 42, Username = "Hero" });
        SignIn(services, 42);
        try
        {
            var arena = services.GetRequiredService<ArenaService>();
            var battles = services.GetRequiredService<IBattleService>();
            var request = new ArenaStartRequest { RulesVersion = 2, ArenaLocationId = 7 };
            request.ReplaceBattleId = (await arena.StartAsync(42, request)).Id;
            var state = await arena.StartAsync(42, request);
            Assert.NotEqual(request.ReplaceBattleId, state.Id);
            Assert.Equal(state.Id, (await arena.StartAsync(42, request)).Id);
            var player = store.Characters.Single();
            var gold = player.Gold;
            var potion = store.ShopItems.First(i => i.Code.Contains("healing"));
            store.CharacterInventoryEntries.Add(new() { PlayerId = player.Id, ShopItemId = potion.Id, Quantity = 1 });
            await Assert.ThrowsAsync<DomainException>(() => arena.UseItemAsync(state.Id, potion.Id));
            Assert.Equal(1, store.CharacterInventoryEntries.Single().Quantity);
            var battle = store.Battles.Single(b => b.Id == state.Id);
            battle.PlayerCurrentHealth--;
            Assert.Equal(state.PlayerMaxHealth, (await arena.UseItemAsync(state.Id, potion.Id)).PlayerCurrentHealth);
            Assert.Equal(0, store.CharacterInventoryEntries.Single().Quantity);
            battle.EnemyCurrentHealth = 1;
            battle.ActiveEffects.Add(new DnDGame.Domain.Engine.Effects.BurnEffect(2, 2, DnDGame.Domain.Engine.Enums.EffectTarget.Enemy));
            var victory = await battles.EndTurnAsync(state.Id);
            Assert.True(victory.RewardsGranted);
            Assert.True(victory.XpReward > 0);
            Assert.NotNull(victory.CardReward);
            Assert.Empty(arena.GetSaves(42));
            await battles.GetBattleStateAsync(state.Id);
            Assert.Equal(gold + 50, player.Gold);
            player.SkillPoints = 3;
            var skills = services.GetRequiredService<ISkillService>();
            var tree = await skills.GetSkillTreeForCurrentPlayerAsync();
            var talent = tree.Skills.First();
            var updated = await skills.UnlockSkillForCurrentPlayerAsync(talent.Id);
            Assert.Equal(3 - talent.Cost, updated.AvailableSkillPoints);
            var next = await arena.StartAsync(42, request);
            Assert.Equal(7, next.EnemyId);
            Assert.Equal(ArenaActor.Snapshot(player).WithSkills([talent.Category]),
                store.Battles.Single(b => b.Id == next.Id).Arena);
        }
        finally { services.GetRequiredService<IHttpContextAccessor>().HttpContext = null; }
    }

    private static ServiceProvider Build()
    {
        var services = new ServiceCollection();
        services.AddCardBattleServices();
        services.AddBattleTurnSystemServices();
        services.AddMockData();
        services.AddScenarioServices();
        // This scenario exercises player actions and rewards, independent of initiative rolls.
        services.AddSingleton<IInitiativeRule, PlayerFirstInitiativeRule>();
        return services.BuildServiceProvider();
    }

    private sealed class PlayerFirstInitiativeRule : IInitiativeRule
    {
        public EngineResult<InitiativeScores> CalculateScores(BattleContext context, IDiceEngine dice)
            => EngineResult<InitiativeScores>.Ok(new InitiativeScores(20, 1, 20, 1));
    }

    private static void SignIn(IServiceProvider provider, int accountId)
    {
        provider.GetRequiredService<IHttpContextAccessor>().HttpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(
                new[] { new Claim(ClaimTypes.NameIdentifier, accountId.ToString()) }, "test"))
        };
    }

    [Fact]
    public async Task Arena_RealEngine_StartResumePlayAndWin_GrantsRewardsOnce()
    {
        using var provider = Build();
        using var scope = provider.CreateScope();
        var services = scope.ServiceProvider;
        var store = services.GetRequiredService<InMemoryGameDataStore>();
        store.Accounts.Add(new Account { Id = 42, Username = "Hero" });
        SignIn(services, 42);
        try
        {
            var arena = services.GetRequiredService<ArenaService>();
            var battleService = services.GetRequiredService<IBattleService>();
            var state = await arena.StartAsync(42, new ArenaStartRequest());
            Assert.Equal("42", Assert.Single(store.Characters).OwnerId);
            Assert.NotEmpty(state.Hand);
            var battle = store.Battles.Single(battle => battle.Id == state.Id);
            Assert.NotEmpty(store.Enemies.Single(enemy => enemy.Id == battle.EnemyId).Name);
            Assert.All(state.Hand, card => Assert.NotEmpty(store.Cards.Single(definition => definition.Id == card.CardId).Name));
            Assert.Equal(state.Id, (await arena.StartAsync(42, new ArenaStartRequest())).Id);
            for (var action = 0; action < 100 && state.Status == GameSessionStatus.InProgress; action++)
            {
                var hand = store.BattleDecks.Single(deck => deck.BattleId == state.Id).Hand;
                var card = hand.FirstOrDefault(card => card.Card.EffectType == EffectType.Damage && card.GetEffectiveCost() <= state.PlayerCurrentEnergy);
                state = card is null
                    ? await battleService.EndTurnAsync(state.Id)
                    : await battleService.PlayCardAsync(state.Id, new PlayCardRequestDto { CardInstanceId = card.InstanceId });
            }
            Assert.Equal(GameSessionStatus.Victory, state.Status);
            Assert.Equal(0, state.EnemyCurrentHealth);
            Assert.True(state.RewardsGranted);
            var xp = store.Characters.Single().CurrentXp;
            Assert.True(xp > 0);
            await Assert.ThrowsAsync<DomainException>(() => battleService.EndTurnAsync(state.Id));
            Assert.Equal(xp, store.Characters.Single().CurrentXp);
            Assert.NotEmpty(await battleService.GetBattleLogAsync(state.Id));
        }
        finally { services.GetRequiredService<IHttpContextAccessor>().HttpContext = null; }
    }

    [Fact]
    public async Task Arena_DiceCanBeKeptAndSpent_WhileStoryUsesItsOwnSession()
    {
        using var provider = Build();
        using var scope = provider.CreateScope();
        var services = scope.ServiceProvider;
        var store = services.GetRequiredService<InMemoryGameDataStore>();
        store.Accounts.Add(new Account { Id = 42, Username = "Hero" });
        SignIn(services, 42);
        try
        {
            var arena = services.GetRequiredService<ArenaService>();
            var battles = services.GetRequiredService<IBattleService>();
            var state = await arena.StartAsync(42, new ArenaStartRequest());
            Assert.False(string.IsNullOrWhiteSpace(state.EnemyName));
            Assert.All(state.Hand, card => Assert.False(string.IsNullOrWhiteSpace(card.Name)));

            var scenario = await services.GetRequiredService<IScenarioService>().StartAsync(42);
            Assert.NotEqual(state.GameSessionId, scenario.GameSessionId);

            var initialRoll = await battles.RollCombatDiceAsync(state.Id, new RollCombatDiceRequest());
            Assert.All(initialRoll.CombatDice, value => Assert.InRange(value, 1, 6));
            Assert.Equal(2, initialRoll.DiceRollsRemaining);
            var reroll = await battles.RollCombatDiceAsync(state.Id,
                new RollCombatDiceRequest { Keep = [true, false, false] });
            Assert.Equal(initialRoll.CombatDice[0], reroll.CombatDice[0]);
            Assert.Equal(1, reroll.DiceRollsRemaining);

            var card = reroll.Hand.First(card => card.EffectType is "Damage" or "Healing" or "Protect");
            var battleDeck = store.BattleDecks.Single(deck => deck.BattleId == state.Id);
            var instance = battleDeck.Hand.Single(entry => entry.InstanceId == card.InstanceId);
            var played = await battles.PlayCardAsync(state.Id,
                new PlayCardRequestDto { CardInstanceId = card.InstanceId, UseDice = true });
            Assert.True(played.DiceConsumed);
            Assert.Equal(0, instance.TemporaryDamageModifier);
            await Assert.ThrowsAsync<DomainException>(
                () => battles.RollCombatDiceAsync(state.Id, new RollCombatDiceRequest()));
        }
        finally { services.GetRequiredService<IHttpContextAccessor>().HttpContext = null; }
    }

    [Fact]
    public async Task ArenaMapsKeepSeparateBattlesWithoutCampaignProgress()
    {
        using var provider = Build();
        using var scope = provider.CreateScope();
        var services = scope.ServiceProvider;
        var store = services.GetRequiredService<InMemoryGameDataStore>();
        store.Accounts.Add(new Account { Id = 42, Username = "Hero" });
        SignIn(services, 42);
        try
        {
            var arena = services.GetRequiredService<ArenaService>();
            Task<BattleStateDto> Start(int location) => arena.StartAsync(42,
                new ArenaStartRequest { ArenaLocationId = location, RulesVersion = 2 });
            await Assert.ThrowsAsync<DomainException>(() => Start(99));
            var woods = await Start(7);
            var peaks = await Start(6);
            Assert.Equal(7, woods.ArenaLocationId);
            Assert.Equal(6, peaks.ArenaLocationId);
            Assert.Null(woods.LocationId);
            Assert.NotEqual(woods.Id, peaks.Id);
            Assert.Equal(woods.Id, (await Start(7)).Id);
            Assert.Single(store.Characters);
            Assert.Empty(store.ScenarioProgresses);
        }
        finally { services.GetRequiredService<IHttpContextAccessor>().HttpContext = null; }
    }

    [Fact]
    public async Task StandaloneArenaResolvesChecksWithoutStoryNodes()
    {
        using var provider = Build();
        using var scope = provider.CreateScope();
        var services = scope.ServiceProvider;
        var store = services.GetRequiredService<InMemoryGameDataStore>();
        store.StoryNodes.Clear();
        store.Accounts.Add(new Account { Id = 42, Username = "Hero" });
        SignIn(services, 42);
        try
        {
            var arena = services.GetRequiredService<ArenaService>();
            var battles = services.GetRequiredService<IBattleService>();
            var state = await arena.StartAsync(42, new ArenaStartRequest { RulesVersion = 2 });
            Assert.Equal("Goblin", state.EnemyName);
            Assert.Equal(2, state.RulesVersion);
            Assert.Empty(store.ScenarioProgresses);
            Assert.Equal(state.Id, (await arena.GetActiveAsync(42))!.Id);
            var deck = store.BattleDecks.Single(d => d.BattleId == state.Id);
            if (!state.AvailableActions.Any(a => a.Difficulty != null))
            {
                var card = deck.DrawPile.First(c => c.Card.EffectType == EffectType.Damage);
                deck.DrawPile.Remove(card);
                deck.Hand.Add(card);
                state = await battles.GetBattleStateAsync(state.Id);
            }
            var attack = state.AvailableActions.First(a => a.CanPlay && a.Difficulty == 8);
            var result = await battles.PlayCardAsync(state.Id, new PlayCardRequestDto { CardInstanceId = attack.CardInstanceId });
            Assert.NotNull(result.LastCheck);
            Assert.DoesNotContain(result.Hand, c => c.InstanceId == attack.CardInstanceId);
            Assert.Empty(store.ScenarioProgresses);
        }
        finally { services.GetRequiredService<IHttpContextAccessor>().HttpContext = null; }
    }

    [Theory]
    [InlineData(1, 1, CheckOutcome.Failure)]
    [InlineData(2, 3, CheckOutcome.Success)]
    [InlineData(6, 6, CheckOutcome.Critical)]
    public void AttackChecksUseStrengthAndTalentBonus(int first, int second, CheckOutcome expected)
    {
        var check = new ArenaActor(14, 1).Resolve(first, second, 0);
        Assert.Equal(expected, check.Outcome);
    }

    [Fact]
    public async Task Arena_BattleCannotBeReadByAnotherAccount()
    {
        using var provider = Build();
        using var scope = provider.CreateScope();
        var services = scope.ServiceProvider;
        var store = services.GetRequiredService<InMemoryGameDataStore>();
        store.Accounts.AddRange(new[] { new Account { Id = 10, Username = "One" }, new Account { Id = 20, Username = "Two" } });
        try
        {
            SignIn(services, 10);
            var arena = services.GetRequiredService<ArenaService>();
            var first = await arena.StartAsync(10, new ArenaStartRequest());
            SignIn(services, 20);
            await arena.StartAsync(20, new ArenaStartRequest());
            await Assert.ThrowsAsync<DomainException>(() => services.GetRequiredService<IBattleService>().GetBattleStateAsync(first.Id));
        }
        finally { services.GetRequiredService<IHttpContextAccessor>().HttpContext = null; }
    }
}
