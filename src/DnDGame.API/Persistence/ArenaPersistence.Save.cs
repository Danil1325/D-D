using System.Text.Json;
using DnDGame.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace DnDGame.API.Persistence;

internal sealed partial class ArenaPersistence
{
    // Preserve IDs allocated by the existing engine. Only one table can have IDENTITY_INSERT on.
    private async Task FlushIdentity<T>(string name) where T : class
    {
        if (!db.ChangeTracker.Entries<T>().Any(e=>e.State==EntityState.Added))
        {
            await db.SaveChangesAsync();
            return;
        }
        // Names are private constants, never request data.
        var sql = "SET IDENTITY_INSERT " + name;
        await db.Database.ExecuteSqlRawAsync(sql + " ON");
        try { await db.SaveChangesAsync(); }
        finally { await db.Database.ExecuteSqlRawAsync(sql + " OFF"); }
    }

    private T Put<T>(T value, params object[] keys) where T : class
    {
        var existing=db.Set<T>().Find(keys);
        if (existing==null) return db.Add(value).Entity;
        var entry=db.Entry(existing);
        foreach(var property in entry.Properties)
            if (!property.Metadata.IsPrimaryKey() && !property.Metadata.IsConcurrencyToken)
                property.CurrentValue=property.Metadata.PropertyInfo!.GetValue(value);
        return existing;
    }

    public async Task SaveAsync(GameUnitOfWork store)
    {
        foreach(var a in store.Accounts)
        {
            var row=db.Set<AccountsRow>().Find(a.Id);
            if(row!=null && row.Username==a.Username && row.Email==a.Email && row.PasswordHash==a.PasswordHash && row.IsActive==a.IsActive) continue;
            Put(new AccountsRow { AccountId=a.Id, Username=a.Username, Email=a.Email, PasswordHash=a.PasswordHash,
                CreatedAt=a.CreatedAt, UpdatedAt=DateTime.UtcNow, LastLoginAt=row?.LastLoginAt, IsActive=a.IsActive,
                NormalizedUsername=a.Username.ToUpperInvariant(), NormalizedEmail=a.Email.ToUpperInvariant() },a.Id);
        }
        await FlushIdentity<AccountsRow>("auth.Accounts");
        foreach(var c in store.Characters)
        {
            var account=store.Accounts.Single(a=>a.CharacterId==c.Id);
            if (c.OwnerId!=account.Id.ToString()) throw new InvalidDataException("Character owner mismatch.");
            Put(new CharactersRow { CharacterId=c.Id, AccountId=account.Id, Name=c.Name, ClassId=c.ClassId, RaceId=c.RaceId,
                CurrentXp=c.CurrentXp, Level=c.Level, Gold=c.Gold, SkillPoints=c.SkillPoints, CreatedAt=c.CreatedAt,
                CurrentHealth=c.CurrentHealth, MaxHealth=c.MaxHealth, Strength=c.Strength, Dexterity=c.Dexterity,
                Intelligence=c.Intelligence, Charisma=c.Charisma }, c.Id);
        }
        await FlushIdentity<CharactersRow>("hero.Characters");
        SaveProgress(store);
        foreach(var i in store.CharacterInventoryEntries)
            Put(new InventoryRow { CharacterId=i.PlayerId, ItemId=i.ShopItemId, Quantity=i.Quantity },i.PlayerId,i.ShopItemId);
        foreach(var u in store.CharacterSkillUnlocks)
            Put(new UnlocksRow { CharacterId=u.PlayerId, SkillId=u.SkillDefinitionId, CurrentRank=1, UnlockedAt=u.UnlockedAt },
                u.PlayerId,u.SkillDefinitionId);
        foreach(var p in store.AchievementProgresses)
            Put(new ProgressRow { CharacterId=p.PlayerId, AchievementId=p.AchievementId, CurrentAmount=p.CurrentAmount,
                CompletedAt=p.CompletedAt },p.PlayerId,p.AchievementId);
        foreach(var e in store.AchievementEvents)
            Put(new AchievementEventsRow { CharacterId=e.PlayerId, EventType=(int)e.Type, EventKey=e.EventKey,
                RecordedAt=e.RecordedAt },e.PlayerId,(int)e.Type,e.EventKey);

        var decks=store.Decks.Where(d=>d.Name.StartsWith("Arena class ")).ToList();
        foreach(var d in decks)
            Put(new DecksRow { DeckId=d.Id, CharacterId=d.CharacterId, Name=d.Name, Description=d.Description },d.Id);
        await FlushIdentity<DecksRow>("cards.Decks");

        var nextCopy=db.Set<OwnedCardsRow>().Local.Select(c=>c.CopyId).DefaultIfEmpty().Max()+1;
        var upgrades=new Dictionary<int,int>();
        foreach(var d in decks)
        {
            var links=db.Set<DeckCardsRow>().Local.Where(l=>l.DeckId==d.Id).OrderBy(l=>l.Position).ToList();
            var assigned=new List<int>();
            var free=links.Select(l=>l.CopyId).Except(d.Cards.Where(copies.ContainsKey).Select(c=>copies[c].CopyId)).ToHashSet();
            foreach(var card in d.Cards)
            {
                if(!copies.TryGetValue(card,out var copy))
                {
                    copy=db.Set<OwnedCardsRow>().Local.FirstOrDefault(c=>free.Contains(c.CopyId) && c.CardId==card.Id);
                    if(copy==null)
                        copy=db.Add(new OwnedCardsRow { CopyId=nextCopy++, CharacterId=d.CharacterId, CardId=card.Id }).Entity;
                    else upgrades[d.Id]=copy.CopyId;
                    free.Remove(copy.CopyId);
                    copy.DamageBonus=card.BaseDamage-templates[card.Id].BaseDamage;
                    copy.UpgradeLevel=Math.Max(0,copy.DamageBonus);
                }
                assigned.Add(copy.CopyId);
            }
            if(assigned.SequenceEqual(links.Select(l=>l.CopyId))) continue;
            db.RemoveRange(links);
            await FlushIdentity<OwnedCardsRow>("cards.OwnedCards");
            db.AddRange(assigned.Select((id,index)=>new DeckCardsRow
                { DeckId=d.Id, CharacterId=d.CharacterId, Position=index, CopyId=id }));
            await db.SaveChangesAsync();
        }
        var sessions=store.GameSessions.Where(s=>s.IsArenaSession).ToDictionary(s=>s.Id);
        foreach(var s in sessions.Values)
            Put(new SessionsRow { SessionId=s.Id, CharacterId=s.CharacterId, LocationId=s.ArenaLocationId, StartedAt=s.StartedAt },s.Id);
        await FlushIdentity<SessionsRow>("combat.Sessions");

        foreach(var s in sessions.Values)
            foreach(var id in s.ExperienceRewardedBattleIds.Where(id=>!store.Battles.Any(b=>b.Id==id)))
                Put(new ImportedWinsRow {LegacyBattleId=id,SessionId=s.Id},id);

        // Close a replaced duel before inserting the successor under UX_ActiveSession.
        foreach(var b in store.Battles.Where(b=>b.Arena!=null && sessions.ContainsKey(b.GameSessionId)).OrderBy(b=>b.Id))
        {
            var prior=db.Set<BattlesRow>().Find(b.Id);
            var deck=store.BattleDecks.Single(d=>d.BattleId==b.Id);
            var snapshot=JsonSerializer.Serialize(new Snapshot(b,deck),Json);
            if (snapshot==prior?.Snapshot) continue;
            var character=sessions[b.GameSessionId].CharacterId;
            var newlyWon=b.RewardsGranted && prior?.Status!=(int)GameSessionStatus.Victory;
            Put(new BattlesRow {BattleId=b.Id, CharacterId=character, SessionId=b.GameSessionId, DeckId=deck.DeckId,
                EnemyId=b.EnemyId, Status=(int)b.Status, Wave=b.Wave, RulesVersion=2, SnapshotVersion=1,
                Snapshot=snapshot, Revision=(prior?.Revision??-1)+1, StartedAt=b.StartedAt, CompletedAt=b.CompletedAt},b.Id);
            await FlushIdentity<BattlesRow>("combat.Battles");
            db.RemoveRange(db.Set<EquipmentRow>().Local.Where(e=>e.BattleId==b.Id).ToList());
            await db.SaveChangesAsync();
            if(b.Status==GameSessionStatus.InProgress)
                for(var i=0;i<b.Equipment.Length;i++)
                    if(b.Equipment[i] is int item)
                        db.Add(new EquipmentRow {CharacterId=character, BattleId=b.Id, Slot=Slots[i], ItemId=item});
            if(newlyWon)
                db.Add(new RewardsRow {BattleId=b.Id, CharacterId=character, Xp=b.XpReward, Gold=b.GoldReward,
                    CopyId=upgrades.TryGetValue(deck.DeckId,out var copy)?copy:null, DamageDelta=b.CardReward==null?0:1,
                    LevelsGained=b.LevelUp?1:0, AwardedAt=b.CompletedAt??DateTime.UtcNow});
            await db.SaveChangesAsync();
        }
        await db.SaveChangesAsync();
    }
}
