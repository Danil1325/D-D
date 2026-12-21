using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DnDGame.API.Persistence;

internal sealed partial class ArenaPersistence
{
    private sealed record Detail(string Collection, string Payload);
    private static readonly JsonSerializerOptions CatalogJson = new() { ReferenceHandler=ReferenceHandler.Preserve };

    private async Task ReadDefinitions(GameUnitOfWork store)
    {
        var details=await db.Database.SqlQueryRaw<Detail>(
            "SELECT Collection, Payload FROM world.CatalogDetails ORDER BY Collection, Position").ToListAsync();
        var groups=details.ToLookup(d=>d.Collection);
        void Fill<T>(string name,List<T> entries)
        {
            foreach(var row in groups[name])
                entries.Add(JsonSerializer.Deserialize<T>(row.Payload,CatalogJson)
                    ?? throw new InvalidDataException($"Invalid SQL catalog: {name}"));
        }

        Fill("Races",store.Races);
        Fill("Classes",store.Classes);
        Fill("Enemies",store.Enemies);
        Fill("Locations",store.Locations);
        Fill("LocationDefinitions",store.LocationDefinitions);
        Fill("LocationEncounterDefinitions",store.LocationEncounterDefinitions);
        Fill("Quests",store.Quests);
        Fill("StoryScenes",store.StoryScenes);
        Fill("Adventures",store.Adventures);
        Fill("StoryNodes",store.StoryNodes);
        Fill("Choices",store.Choices);
        Fill("CollectionEntries",store.CollectionEntries);
        Fill("Cards",store.Cards);

        if(store.Races.Count==0 || store.Classes.Count==0 || store.Enemies.Count==0) throw new InvalidDataException("Missing SQL catalog details.");
        var ranges=await db.Database.SqlQueryRaw<RangeInfo>(
            "SELECT RaceId,AttributeCode,MinValue,MaxValue FROM hero.Ranges ORDER BY RaceId,AttributeCode").ToListAsync();
        foreach(var r in ranges)
            store.RaceAttributeRanges.Add(new() {Id=store.RaceAttributeRanges.Count+1,RaceId=r.RaceId,
                Attribute=Enum.Parse<DnDGame.Domain.Enums.AttributeType>(r.AttributeCode),MinValue=r.MinValue,MaxValue=r.MaxValue});
        foreach(var p in await db.Database.SqlQueryRaw<PortraitInfo>(
            "SELECT RaceId,ClassId,AssetKey FROM hero.Portraits ORDER BY RaceId,ClassId").ToListAsync())
            store.Portraits.Add(new() {Id=store.Portraits.Count+1,RaceId=p.RaceId,ClassId=p.ClassId,ImagePath=p.AssetKey});
        foreach(var r in await db.Database.SqlQueryRaw<TraitInfo>(
            "SELECT TraitId,RaceId,Name,Description,IconKey FROM hero.Traits ORDER BY TraitId").ToListAsync())
            store.RaceTraits.Add(new(){Id=r.TraitId,RaceId=r.RaceId,Name=r.Name,Description=r.Description,IconKey=r.IconKey});
        foreach(var f in await db.Database.SqlQueryRaw<FeatureInfo>(
            "SELECT FeatureId,ClassId,Name,Description,LevelAcquired FROM hero.Features ORDER BY FeatureId").ToListAsync())
            store.ClassFeatures.Add(new(){Id=f.FeatureId,ClassId=f.ClassId,Name=f.Name,Description=f.Description,LevelAcquired=f.LevelAcquired});
        foreach(var t in await db.Database.SqlQueryRaw<TalentInfo>(
            "SELECT TalentId,Name,Description,MinLevel,AttributeCode,BonusValue FROM hero.Talents ORDER BY TalentId").ToListAsync())
            store.Talents.Add(new(){Id=t.TalentId,Name=t.Name,Description=t.Description,MinLevel=t.MinLevel,
                AppliesToAttribute=t.AttributeCode==null?null:Enum.Parse<DnDGame.Domain.Enums.AttributeType>(t.AttributeCode),BonusValue=t.BonusValue});
        foreach(var a in await db.Database.SqlQueryRaw<AchievementInfo>(
            "SELECT AchievementId,Code,Title,Description,EventType,TargetAmount FROM hero.Achievements ORDER BY AchievementId").ToListAsync())
            store.Achievements.Add(new(){Id=a.AchievementId,Code=a.Code,Title=a.Title,Description=a.Description,
                Type=(DnDGame.Domain.Enums.AchievementType)a.EventType,TargetAmount=a.TargetAmount});
        foreach(var l in await db.Database.SqlQueryRaw<LocationInfo>(
            "SELECT LocationId,Name,BackgroundKey,MinLevel,MaxLevel,IsSafe FROM world.Locations").ToListAsync())
        {
            var location=store.LocationDefinitions.Single(x=>(int)x.Id==l.LocationId);
            location.Name=l.Name;
            location.BackgroundImage=l.BackgroundKey;
            location.RecommendedMinimumLevel=l.MinLevel;
            location.RecommendedMaximumLevel=l.MaxLevel;
            location.IsSafeLocation=l.IsSafe;
        }
        var starters=await db.Set<StartersRow>().AsNoTracking().OrderBy(s=>s.CardId).ToListAsync();
        foreach(var group in starters.GroupBy(s=>s.ClassId))
            store.Starters.Add(group.Key,group.Select(s=>(s.CardId,s.Quantity)).ToList());
    }

    private sealed record TraitInfo(int TraitId,int RaceId,string Name,string Description,string IconKey);
    private sealed record FeatureInfo(int FeatureId,int ClassId,string Name,string Description,int LevelAcquired);
    private sealed record TalentInfo(int TalentId,string Name,string Description,int MinLevel,string? AttributeCode,int BonusValue);
    private sealed record AchievementInfo(int AchievementId,string Code,string Title,string Description,int EventType,int TargetAmount);
    private sealed record LocationInfo(int LocationId,string Name,string BackgroundKey,int MinLevel,int MaxLevel,bool IsSafe);
}
