using Microsoft.EntityFrameworkCore;

namespace DnDGame.API.Persistence;

internal sealed class AshtoniaDbContext(DbContextOptions<AshtoniaDbContext> options) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder builder)
    {
        void Map<T>(string schema, string table, params string[] keys) where T : class
        {
            var entity = builder.Entity<T>().ToTable(table, schema);
            entity.HasKey(keys);
            if (keys.Length == 1) entity.Property(keys[0]).ValueGeneratedNever();
            if (typeof(T).GetProperty("Version") != null) entity.Property<byte[]>("Version").IsRowVersion();
        }

        Map<GameProgressRow>("hero", "GameProgress", "CharacterId");
        Map<AccountsRow>("auth", "Accounts", "AccountId");
        Map<CharactersRow>("hero", "Characters", "CharacterId");
        Map<SkillsRow>("hero", "Skills", "SkillId");
        Map<UnlocksRow>("hero", "Unlocks", "CharacterId", "SkillId");
        Map<EnemiesRow>("world", "Enemies", "EnemyId");
        Map<CardsRow>("cards", "Cards", "CardId");
        Map<EffectsRow>("cards", "Effects", "CardId", "Position");
        Map<StartersRow>("cards", "Starters", "ClassId", "CardId");
        Map<OwnedCardsRow>("cards", "OwnedCards", "CopyId");
        Map<DecksRow>("cards", "Decks", "DeckId");
        Map<DeckCardsRow>("cards", "DeckCards", "DeckId", "Position");
        Map<ItemsRow>("market", "Items", "ItemId");
        Map<InventoryRow>("market", "Inventory", "CharacterId", "ItemId");
        Map<SessionsRow>("combat", "Sessions", "SessionId");
        Map<BattlesRow>("combat", "Battles", "BattleId");
        Map<EquipmentRow>("combat", "Equipment", "BattleId", "Slot");
        Map<RewardsRow>("combat", "Rewards", "BattleId");
        Map<ImportedWinsRow>("combat", "ImportedWins", "LegacyBattleId");
        Map<ProgressRow>("hero", "Progress", "CharacterId", "AchievementId");
        Map<AchievementEventsRow>("hero", "AchievementEvents", "CharacterId", "EventType", "EventKey");
    }
}
