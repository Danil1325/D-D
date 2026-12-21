using System.Text.Json;
using DnDGame.Domain.Entities.Cards;
using DnDGame.Domain.Entities.Game;
using DnDGame.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace DnDGame.API.Persistence;

internal sealed partial class ArenaPersistence(AshtoniaDbContext db)
{
    private sealed record Snapshot(Battle Battle, BattleDeck Deck);
    private static readonly JsonSerializerOptions Json = ArenaJson.Options;
    private static DateTime Utc(DateTime value) => DateTime.SpecifyKind(value, DateTimeKind.Utc);
    private readonly Dictionary<int, Card> templates = [];
    private readonly Dictionary<Card, OwnedCardsRow> copies = new(ReferenceEqualityComparer.Instance);
    private static readonly string[] Slots = ["Weapon", "Armor", "Amulet", "Amulet2"];

    public async Task LockAsync(bool readOnly)
    {
        var mode = readOnly ? "Shared" : "Exclusive";
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            DECLARE @rc int;
            EXEC @rc = sys.sp_getapplock @Resource='Ashtonia.Profiles', @LockMode={mode},
                @LockOwner='Transaction', @LockTimeout=10000;
            IF @rc<0 THROW 51000,'Profile lock unavailable',1;
            """);
    }

    private async Task LoadCatalog(GameUnitOfWork store)
    {
        await ReadDefinitions(store);
        // Keep the original rich descriptions and navigation objects where SQL only has a subset.
        foreach (var row in await db.Database.SqlQueryRaw<RaceInfo>("SELECT RaceId, Name, Description FROM hero.Races").ToListAsync())
        {
            var race = store.Races.Single(r => r.Id == row.RaceId);
            race.Name = row.Name;
            race.Description = row.Description;
        }
        foreach (var row in await db.Database.SqlQueryRaw<ClassInfo>("SELECT ClassId, Name, PrimaryAttribute, Description FROM hero.Classes").ToListAsync())
        {
            var role = store.Classes.Single(r => r.Id == row.ClassId);
            role.Name = row.Name;
            role.PrimaryAttribute = Enum.Parse<AttributeType>(row.PrimaryAttribute);
            role.Description = row.Description;
        }
        var effects = await db.Set<EffectsRow>().AsNoTracking().Where(e => e.Position == 0).ToDictionaryAsync(e => e.CardId);
        foreach (var row in await db.Set<CardsRow>().AsNoTracking().OrderBy(c=>c.CardId).ToListAsync())
        {
            var effect = effects[row.CardId];
            if (row.CardId < 10000)
            {
                var original = store.Cards.Single(c=>c.Id==row.CardId);
                original.Name=row.Name;
                original.Description=row.Description;
                original.IsActive=row.IsActive;
                original.RequiredClassId=row.RequiredClassId;
                original.RequiredLevel=row.RequiredLevel;
                original.BaseDamage=effect.Magnitude;
                // SQL stores a non-negative cost. Preserve signed legacy modifiers in the detail record.
                if (original.BaseCost>=0 || row.BaseCost!=0) original.BaseCost=row.BaseCost;
                continue;
            }
            var card = new Card
            {
                Id=row.CardId, Name=row.Name, Description=row.Description, BaseCost=row.BaseCost,
                CardType=(CardType)row.CardType, Rarity=(CardRarity)row.Rarity, Category=(CardCategory)row.Category,
                RequiredClassId=row.RequiredClassId, RequiredLevel=row.RequiredLevel, IsActive=row.IsActive,
                TargetType=Enum.Parse<TargetType>(effect.TargetCode), BaseDamage=effect.Magnitude,
                ActiveEffect=effect.EffectCode == "Burn" ? "Burn" : "",
                EffectType=effect.EffectCode == "Burn" ? EffectType.StatusEffect : Enum.Parse<EffectType>(effect.EffectCode)
            };
            templates.Add(card.Id, card);
        }
        if (templates.Count == 0) throw new InvalidDataException("Missing Arena starter cards.");
        foreach(var starter in store.Starters.Values)
            if(starter.Sum(s=>s.Quantity)!=20 || starter.Any(s=>!templates.ContainsKey(s.CardId)))
                throw new InvalidDataException("Invalid SQL starter deck.");
        store.Cards.AddRange(templates.Values);
        var items = await db.Set<ItemsRow>().AsNoTracking().Where(i=>i.IsActive).ToListAsync();
        store.ShopItems.Clear();
        foreach (var i in items)
            store.ShopItems.Add(new() {Id=i.ItemId, Code=i.Code, Name=i.Name, Category=(ShopItemCategory)i.Category,
                BuyPrice=i.BuyPrice, SellPrice=i.SellPrice});
        store.SkillDefinitions.Clear();
        foreach (var s in await db.Set<SkillsRow>().AsNoTracking().ToListAsync())
            store.SkillDefinitions.Add(new() {Id=s.SkillId, Name=s.Name, Code=s.Code, RaceId=s.RaceId, ClassId=s.ClassId,
                Description=s.Description, Category=(SkillCategory)s.Category, IconKey=s.IconKey, Cost=s.Cost});
        foreach (var e in await db.Set<EnemiesRow>().AsNoTracking().ToListAsync())
        {
            var enemy = store.Enemies.Single(x=>x.Id==e.EnemyId);
            enemy.Health=e.Health;
            enemy.Name=e.Name;
            enemy.Defense=e.Defense;
            enemy.AttackBonus=e.AttackBonus;
            enemy.DamageAmount=e.DamageAmount;
            enemy.XpReward=e.XpReward;
        }
    }

    private sealed record RaceInfo(int RaceId, string Name, string Description);
    private sealed record ClassInfo(int ClassId, string Name, string PrimaryAttribute, string Description);
    private sealed record RangeInfo(int RaceId, string AttributeCode, int MinValue, int MaxValue);
    private sealed record PortraitInfo(int RaceId, int ClassId, string AssetKey);

    public async Task LoadAsync(GameUnitOfWork store)
    {
        await LoadCatalog(store);
        foreach (var a in await db.Set<AccountsRow>().ToListAsync())
            store.Accounts.Add(new() {Id=a.AccountId, Username=a.Username, Email=a.Email,
                PasswordHash=a.PasswordHash, IsActive=a.IsActive, CreatedAt=Utc(a.CreatedAt)});
        foreach (var c in await db.Set<CharactersRow>().ToListAsync())
        {
            store.Accounts.Single(a=>a.Id==c.AccountId).CharacterId=c.CharacterId;
            store.Characters.Add(new() {Id=c.CharacterId, OwnerId=c.AccountId.ToString(), Name=c.Name,
                RaceId=c.RaceId, ClassId=c.ClassId, Level=c.Level, CurrentXp=c.CurrentXp,
                Gold=c.Gold, SkillPoints=c.SkillPoints, CreatedAt=Utc(c.CreatedAt), MaxHealth=c.MaxHealth,
                CurrentHealth=c.CurrentHealth, Strength=c.Strength, Intelligence=c.Intelligence,
                Dexterity=c.Dexterity, Charisma=c.Charisma});
        }
        foreach (var i in await db.Set<InventoryRow>().ToListAsync())
            store.CharacterInventoryEntries.Add(new() {PlayerId=i.CharacterId, ShopItemId=i.ItemId, Quantity=i.Quantity});
        foreach (var u in await db.Set<UnlocksRow>().ToListAsync())
            store.CharacterSkillUnlocks.Add(new() {PlayerId=u.CharacterId, SkillDefinitionId=u.SkillId, UnlockedAt=Utc(u.UnlockedAt)});
        foreach (var p in await db.Set<ProgressRow>().ToListAsync())
            store.AchievementProgresses.Add(new() {PlayerId=p.CharacterId, AchievementId=p.AchievementId,
                CurrentAmount=p.CurrentAmount, CompletedAt=p.CompletedAt});
        foreach (var e in await db.Set<AchievementEventsRow>().ToListAsync())
            store.AchievementEvents.Add(new() {PlayerId=e.CharacterId, Type=(AchievementType)e.EventType,
                EventKey=e.EventKey, RecordedAt=Utc(e.RecordedAt)});
        var owned = await db.Set<OwnedCardsRow>().ToDictionaryAsync(c=>c.CopyId);
        var links = await db.Set<DeckCardsRow>().OrderBy(c=>c.Position).ToListAsync();
        foreach (var d in await db.Set<DecksRow>().Where(d=>d.Name.StartsWith("Arena class ")).ToListAsync())
        {
            var deck = new Deck {Id=d.DeckId, Name=d.Name, CharacterId=d.CharacterId, Description=d.Description};
            foreach (var link in links.Where(l=>l.DeckId==d.DeckId))
            {
                var copy=owned[link.CopyId];
                var card=JsonSerializer.Deserialize<Card>(JsonSerializer.Serialize(templates[copy.CardId], Json), Json)!;
                if (copy.DamageBonus != 0)
                {
                    card.BaseDamage+=copy.DamageBonus;
                    card.Name+="+";
                    card.Description=$"Deal {card.BaseDamage} base damage.";
                }
                deck.Cards.Add(card);
                copies.Add(card,copy);
            }
            store.Decks.Add(deck);
        }
        foreach (var s in await db.Set<SessionsRow>().ToListAsync())
            store.GameSessions.Add(new() {Id=s.SessionId, CharacterId=s.CharacterId, IsArenaSession=true,
                ArenaLocationId=s.LocationId, StartedAt=Utc(s.StartedAt)});
        foreach(var w in await db.Set<ImportedWinsRow>().ToListAsync())
            store.GameSessions.Single(s=>s.Id==w.SessionId).ExperienceRewardedBattleIds.Add(w.LegacyBattleId);
        await db.Set<EquipmentRow>().LoadAsync();
        await db.Set<RewardsRow>().LoadAsync();
        foreach (var b in await db.Set<BattlesRow>().OrderBy(b=>b.BattleId).ToListAsync())
        {
            if (b.SnapshotVersion!=1) throw new InvalidDataException("Unsupported Arena snapshot.");
            var state=JsonSerializer.Deserialize<Snapshot>(b.Snapshot,Json)!;
            if (state.Battle.Id!=b.BattleId || state.Deck.BattleId!=b.BattleId ||
                state.Battle.GameSessionId!=b.SessionId || state.Deck.DeckId!=b.DeckId ||
                (int)state.Battle.Status!=b.Status) throw new InvalidDataException("Invalid Arena snapshot.");
            state.Deck.Deck=store.Decks.Single(d=>d.Id==b.DeckId);
            store.Battles.Add(state.Battle);
            store.BattleDecks.Add(state.Deck);
            if (state.Battle.RewardsGranted)
                store.GameSessions.Single(s=>s.Id==b.SessionId).ExperienceRewardedBattleIds.Add(b.BattleId);
        }
        await LoadProgress(store);
        store.SynchronizeRuntimeIdCounters();
    }
}
