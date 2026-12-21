using System.Text.Json;
using DnDGame.Domain.Entities.Cards;
using DnDGame.Domain.Entities.Characters;
using DnDGame.Domain.Entities.Game;
using DnDGame.Domain.Entities.Locations;
using Microsoft.EntityFrameworkCore;

namespace DnDGame.API.Persistence;

internal sealed class GameProgressRow
{
    public int CharacterId {get;set;}
    public required string Payload {get;set;}
    public byte[] Version {get;set;} = null!;
}

internal sealed partial class ArenaPersistence
{
    // Only state not represented in the relational Arena tables belongs in this document.
    private sealed record ProgressDocument(
        List<GameSession> Sessions, List<Deck> Decks, List<Snapshot> Battles,
        List<ScenarioProgress> Scenes, List<PlayerQuest> Quests, List<SessionLogEntry> Log,
        List<LocationProgress> Locations, List<PlayerCard> Collection);

    private async Task LoadProgress(GameUnitOfWork store)
    {
        foreach (var row in await db.Set<GameProgressRow>().ToListAsync())
        {
            var state=JsonSerializer.Deserialize<ProgressDocument>(row.Payload,Json)
                ?? throw new InvalidDataException("Missing character progress.");
            if (state.Sessions.Any(s=>s.CharacterId!=row.CharacterId) ||
                state.Decks.Any(d=>d.CharacterId!=row.CharacterId))
                throw new InvalidDataException("Invalid progress owner.");
            store.GameSessions.AddRange(state.Sessions);
            store.Decks.AddRange(state.Decks);
            store.ScenarioProgresses.AddRange(state.Scenes);
            store.PlayerQuests.AddRange(state.Quests);
            store.SessionLogEntries.AddRange(state.Log);
            store.LocationProgresses.AddRange(state.Locations);
            foreach (var duel in state.Battles)
            {
                duel.Deck.Deck=store.Decks.Single(d=>d.Id==duel.Deck.DeckId && d.CharacterId==row.CharacterId);
                store.Battles.Add(duel.Battle);
                store.BattleDecks.Add(duel.Deck);
            }
            var collection=new CardCollection(row.CharacterId);
            foreach(var card in state.Collection)
            {
                card.Card=store.Cards.Single(c=>c.Id==card.CardId);
                collection.Cards.Add(card);
            }
            store.CardCollections.Add(collection);
        }
        var talents=await db.Database.SqlQueryRaw<UnlockedTalent>(
            "SELECT CharacterId,TalentId,AcquiredAtLevel FROM hero.CharacterTalents ORDER BY CharacterId,TalentId").ToListAsync();
        foreach(var t in talents)
            store.CharacterTalents.Add(new CharacterTalent { Id=store.CharacterTalents.Count+1,CharacterId=t.CharacterId,
                TalentId=t.TalentId,AcquiredAtLevel=t.AcquiredAtLevel });
    }

    private sealed record UnlockedTalent(int CharacterId,int TalentId,int AcquiredAtLevel);

    private void SaveProgress(GameUnitOfWork store)
    {
        foreach(var hero in store.Characters)
        {
            var sessions=store.GameSessions.Where(s=>s.CharacterId==hero.Id).ToList();
            var ids=sessions.Select(s=>s.Id).ToHashSet();
            var duels=store.Battles.Where(b=>ids.Contains(b.GameSessionId) && b.Arena==null)
                .Select(b=>new Snapshot(b,store.BattleDecks.Single(d=>d.BattleId==b.Id))).ToList();
            var state=new ProgressDocument(
                sessions.Where(s=>!s.IsArenaSession).ToList(),
                store.Decks.Where(d=>d.CharacterId==hero.Id && !d.Name.StartsWith("Arena class ")).ToList(),
                duels,store.ScenarioProgresses.Where(p=>ids.Contains(p.GameSessionId)).ToList(),
                store.PlayerQuests.Where(p=>ids.Contains(p.GameSessionId)).ToList(),
                store.SessionLogEntries.Where(e=>ids.Contains(e.GameSessionId)).ToList(),
                store.LocationProgresses.Where(p=>p.PlayerId==hero.Id).ToList(),
                store.CardCollections.SingleOrDefault(c=>c.PlayerCharacterId==hero.Id)?.Cards.ToList()??[]);
            Put(new GameProgressRow { CharacterId=hero.Id,Payload=JsonSerializer.Serialize(state,Json) },hero.Id);
        }
    }
}
