namespace DnDGame.API.Persistence;

internal sealed class AccountsRow
{
    public int AccountId { get; set; }
    public string Username { get; set; } = null!;
    public string NormalizedUsername { get; set; } = null!;
    public string Email { get; set; } = null!;
    public string NormalizedEmail { get; set; } = null!;
    public string PasswordHash { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? LastLoginAt { get; set; }
    public bool IsActive { get; set; }
    public byte[] Version { get; set; } = null!;
}

internal sealed class CharactersRow
{
    public int CharacterId { get; set; }
    public int AccountId { get; set; }
    public string Name { get; set; } = null!;
    public int RaceId { get; set; }
    public int ClassId { get; set; }
    public int MaxHealth { get; set; }
    public int CurrentHealth { get; set; }
    public int Strength { get; set; }
    public int Dexterity { get; set; }
    public int Intelligence { get; set; }
    public int Charisma { get; set; }
    public int Level { get; set; }
    public int CurrentXp { get; set; }
    public int SkillPoints { get; set; }
    public int Gold { get; set; }
    public DateTime CreatedAt { get; set; }
    public byte[] Version { get; set; } = null!;
}

internal sealed class SkillsRow
{
    public int SkillId { get; set; }
    public string Code { get; set; } = null!;
    public int RaceId { get; set; }
    public int ClassId { get; set; }
    public string Name { get; set; } = null!;
    public string Description { get; set; } = null!;
    public string IconKey { get; set; } = null!;
    public int Category { get; set; }
    public int Cost { get; set; }
    public int RequiredLevel { get; set; }
    public int MaxRank { get; set; }
}

internal sealed class UnlocksRow
{
    public int CharacterId { get; set; }
    public int SkillId { get; set; }
    public int CurrentRank { get; set; }
    public DateTime UnlockedAt { get; set; }
}

internal sealed class EnemiesRow
{
    public int EnemyId { get; set; }
    public string Name { get; set; } = null!;
    public int Family { get; set; }
    public int Tier { get; set; }
    public int Health { get; set; }
    public int Defense { get; set; }
    public int AttackBonus { get; set; }
    public int DamageAmount { get; set; }
    public int XpReward { get; set; }
    public string AbilityText { get; set; } = null!;
    public string ImageKey { get; set; } = null!;
}

internal sealed class CardsRow
{
    public int CardId { get; set; }
    public string Name { get; set; } = null!;
    public string Description { get; set; } = null!;
    public int CardType { get; set; }
    public int Category { get; set; }
    public int Rarity { get; set; }
    public int BaseCost { get; set; }
    public int RequiredLevel { get; set; }
    public int? RequiredClassId { get; set; }
    public string? AssetKey { get; set; }
    public bool IsActive { get; set; }
}

internal sealed class EffectsRow
{
    public int CardId { get; set; }
    public int Position { get; set; }
    public string EffectCode { get; set; } = null!;
    public string TargetCode { get; set; } = null!;
    public int Magnitude { get; set; }
    public int Duration { get; set; }
    public string? ScalingAttribute { get; set; }
    public string? ConditionCode { get; set; }
}

internal sealed class StartersRow
{
    public int ClassId { get; set; }
    public int CardId { get; set; }
    public int Quantity { get; set; }
}

internal sealed class OwnedCardsRow
{
    public int CopyId { get; set; }
    public int CharacterId { get; set; }
    public int CardId { get; set; }
    public int UpgradeLevel { get; set; }
    public int DamageBonus { get; set; }
}

internal sealed class DecksRow
{
    public int DeckId { get; set; }
    public int CharacterId { get; set; }
    public string Name { get; set; } = null!;
    public string Description { get; set; } = null!;
    public byte[] Version { get; set; } = null!;
}

internal sealed class DeckCardsRow
{
    public int CharacterId { get; set; }
    public int DeckId { get; set; }
    public int Position { get; set; }
    public int CopyId { get; set; }
}

internal sealed class ItemsRow
{
    public int ItemId { get; set; }
    public string Code { get; set; } = null!;
    public string Name { get; set; } = null!;
    public int Category { get; set; }
    public string AssetKey { get; set; } = null!;
    public int BuyPrice { get; set; }
    public int SellPrice { get; set; }
    public bool Stackable { get; set; }
    public bool IsActive { get; set; }
}

internal sealed class InventoryRow
{
    public int CharacterId { get; set; }
    public int ItemId { get; set; }
    public int Quantity { get; set; }
    public byte[] Version { get; set; } = null!;
}

internal sealed class SessionsRow
{
    public int SessionId { get; set; }
    public int CharacterId { get; set; }
    public int? LocationId { get; set; }
    public DateTime StartedAt { get; set; }
    public byte[] Version { get; set; } = null!;
}

internal sealed class BattlesRow
{
    public int BattleId { get; set; }
    public int CharacterId { get; set; }
    public int SessionId { get; set; }
    public int DeckId { get; set; }
    public int EnemyId { get; set; }
    public int Status { get; set; }
    public int Wave { get; set; }
    public int RulesVersion { get; set; }
    public int SnapshotVersion { get; set; }
    public int Revision { get; set; }
    public string Snapshot { get; set; } = null!;
    public DateTime StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public byte[] Version { get; set; } = null!;
}

internal sealed class EquipmentRow
{
    public int CharacterId { get; set; }
    public int BattleId { get; set; }
    public string Slot { get; set; } = null!;
    public int ItemId { get; set; }
    public Guid? InstanceId { get; set; }
}

internal sealed class RewardsRow
{
    public int BattleId { get; set; }
    public int CharacterId { get; set; }
    public int Xp { get; set; }
    public int Gold { get; set; }
    public int? CopyId { get; set; }
    public int DamageDelta { get; set; }
    public int LevelsGained { get; set; }
    public DateTime AwardedAt { get; set; }
}

internal sealed class ImportedWinsRow
{
    public int LegacyBattleId { get; set; }
    public int SessionId { get; set; }
}

internal sealed class ProgressRow
{
    public int CharacterId { get; set; }
    public int AchievementId { get; set; }
    public int CurrentAmount { get; set; }
    public DateTime? CompletedAt { get; set; }
}

internal sealed class AchievementEventsRow
{
    public int CharacterId { get; set; }
    public int EventType { get; set; }
    public string EventKey { get; set; } = null!;
    public DateTime RecordedAt { get; set; }
}
