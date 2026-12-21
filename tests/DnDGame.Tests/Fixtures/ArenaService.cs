using DnDGame.Domain.Entities.Cards;
using DnDGame.Domain.Enums;

namespace DnDGame.MockData;

internal sealed class StarterFixture(InMemoryGameDataStore store)
{
    public void Seed()
    {
        foreach (var id in Enumerable.Range(1,4))
            store.Starters[id] = EnsureStarterCatalog(id).Select(card => (card.Id,4)).ToList();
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
