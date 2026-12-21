using DnDGame.Domain.Entities.Characters;
using DnDGame.Domain.Enums;

namespace DnDGame.Domain.Engine.Battle;

public enum CheckOutcome { Failure, Success, Critical }
public record DiceCheck(int First, int Second, int Difficulty, int Modifier, CheckOutcome Outcome);

public record ArenaActor(int PrimaryStat, int TalentBonus)
{
    public int AttackBonus { get; init; }
    public int BlockBonus { get; init; }
    public int HealingBonus { get; init; }
    public int EnergyBonus { get; init; }
    public int WeaponBonus { get; init; }
    public int ArmorBonus { get; init; }
    public int CharmBonus { get; init; }

    public ArenaActor WithSkills(IEnumerable<SkillCategory> categories)
    {
        var ranks = categories.GroupBy(category => category).ToDictionary(group => group.Key, group => group.Count());
        return this with
        {
            AttackBonus = ranks.GetValueOrDefault(SkillCategory.Combat),
            BlockBonus = ranks.GetValueOrDefault(SkillCategory.Defense),
            HealingBonus = 2 * ranks.GetValueOrDefault(SkillCategory.Survival),
            EnergyBonus = ranks.GetValueOrDefault(SkillCategory.Utility),
            TalentBonus = TalentBonus + ranks.GetValueOrDefault(SkillCategory.Magic)
        };
    }

    public const int Difficulty = 8;

    public static int Opponent(int? location, int wins)
    {
        int[] opponents = location switch
        {
            1 => [7, 13, 16],
            2 => [19, 2, 20],
            3 => [4, 1, 19],
            4 => [7, 19, 5],
            5 => [4, 5, 16],
            6 => [1, 7, 10],
            7 => [4, 7, 19],
            _ => [4, 1, 5]
        };
        return opponents[wins % opponents.Length];
    }

    public int Modifier(int bonus) => (int)Math.Floor((PrimaryStat + bonus - 10) / 2.0);

    /// <summary>
    /// The attribute a character attacks with: the class catalog's primary
    /// attribute, falling back to the seeded classes (1 Healer, 2 Warrior,
    /// 3 Magician, 4 Bard) when the class is not loaded.
    /// </summary>
    public static (AttributeType Attribute, int Score) PrimaryAttribute(PlayerCharacter player)
    {
        var attribute = player.CharacterClass?.PrimaryAttribute is AttributeType primary && primary != AttributeType.Health
            ? primary
            : player.ClassId switch
            {
                3 => AttributeType.Intelligence,
                1 or 4 => AttributeType.Charisma,
                _ => AttributeType.Strength
            };
        var score = attribute switch
        {
            AttributeType.Intelligence => player.Intelligence,
            AttributeType.Charisma => player.Charisma,
            AttributeType.Dexterity => player.Dexterity,
            _ => player.Strength
        };
        return (attribute, score);
    }

    public static ArenaActor Snapshot(PlayerCharacter player)
    {
        var (attribute, score) = PrimaryAttribute(player);
        return new(score,
        player.Talents.Where(t => t.AcquiredAtLevel <= player.Level)
            .Select(t => t.Talent)
            .Where(t => t != null && (t.AppliesToAttribute is null || t.AppliesToAttribute == attribute))
            .Sum(t => t!.BonusValue));
    }

    public DiceCheck Resolve(int first, int second, int strengthBonus)
    {
        var modifier = Modifier(strengthBonus) + TalentBonus;
        var outcome = (first, second) switch
        {
            (1, 1) => CheckOutcome.Failure,
            (6, 6) => CheckOutcome.Critical,
            _ when first + second + modifier >= Difficulty => CheckOutcome.Success,
            _ => CheckOutcome.Failure
        };
        return new(first, second, Difficulty, modifier, outcome);
    }
}
