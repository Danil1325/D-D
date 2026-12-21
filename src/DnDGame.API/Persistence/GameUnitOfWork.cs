using DnDGame.Domain.Entities.Accounts;
using DnDGame.Domain.Entities.Achievements;
using DnDGame.Domain.Entities.Characters;
using DnDGame.Domain.Entities.Collection;
using DnDGame.Domain.Entities.Cards;
using DnDGame.Domain.Entities.Classes;
using DnDGame.Domain.Entities.Enemies;
using DnDGame.Domain.Entities.Game;
using DnDGame.Domain.Entities.Locations;
using DnDGame.Domain.Entities.Portraits;
using DnDGame.Domain.Entities.Races;
using DnDGame.Domain.Entities.Shop;
using DnDGame.Domain.Entities.Skills;
using DnDGame.Domain.Entities.Talents;

namespace DnDGame.API.Persistence;

/// <summary>One request only. Hydrated inside the EF transaction before MVC dispatch.</summary>
public class GameUnitOfWork
{
    public Dictionary<int, List<(int CardId, int Quantity)>> Starters { get; } = new();
    public List<Race> Races { get; } = new();
    public List<RaceTrait> RaceTraits { get; } = new();
    public List<RaceAttributeRange> RaceAttributeRanges { get; } = new();
    public List<CharacterClass> Classes { get; } = new();
    public List<ClassFeature> ClassFeatures { get; } = new();
    public List<CharacterPortrait> Portraits { get; } = new();
    public List<Talent> Talents { get; } = new();
    public List<Enemy> Enemies { get; } = new();
    public List<Location> Locations { get; } = new();
    public List<LocationDefinition> LocationDefinitions { get; } = new();
    public List<LocationEncounterDefinition> LocationEncounterDefinitions { get; } = new();
    public List<Quest> Quests { get; } = new();
    public List<StoryScene> StoryScenes { get; } = new();
    public List<Adventure> Adventures { get; } = new();
    public List<StoryNode> StoryNodes { get; } = new();
    public List<Choice> Choices { get; } = new();
    public List<Card> Cards { get; } = new();
    public List<Achievement> Achievements { get; } = new();
    public List<SkillDefinition> SkillDefinitions { get; } = new();
    public List<CollectionEntry> CollectionEntries { get; } = new();
    public List<ShopItem> ShopItems { get; } = new();

    public List<PlayerCharacter> Characters { get; } = new();
    public List<CharacterTalent> CharacterTalents { get; } = new();
    public List<GameSession> GameSessions { get; } = new();
    public List<SessionLogEntry> SessionLogEntries { get; } = new();

    public List<CardCollection> CardCollections { get; } = new();

    public List<Deck> Decks { get; } = new();

    public List<Battle> Battles { get; } = new();
    public List<BattleDeck> BattleDecks { get; } = new();

    public List<PlayerQuest> PlayerQuests { get; } = new();
    public List<ScenarioProgress> ScenarioProgresses { get; } = new();

    public List<LocationProgress> LocationProgresses { get; } = new();

    public List<AchievementProgress> AchievementProgresses { get; } = new();

    public List<AchievementEvent> AchievementEvents { get; } = new();

    public List<CharacterSkillUnlock> CharacterSkillUnlocks { get; } = new();

    public List<CharacterInventoryEntry> CharacterInventoryEntries { get; } = new();

    public List<Account> Accounts { get; } = new();

    private int _nextCharacterId = 1;
    private int _nextCharacterTalentId = 1;
    private int _nextGameSessionId = 1;
    private int _nextLogEntryId = 1;
    private int _nextDeckId = 1;
    private int _nextBattleId = 1;
    private int _nextBattleDeckId = 1;
    private int _nextAccountId = 1;
    private int _nextPlayerQuestId = 1;
    private int _nextScenarioProgressId = 1;

    public int GetNextCharacterId() => _nextCharacterId++;
    public int GetNextCharacterTalentId() => _nextCharacterTalentId++;
    public int GetNextGameSessionId() => _nextGameSessionId++;
    public int GetNextLogEntryId() => _nextLogEntryId++;
    public int GetNextDeckId() => _nextDeckId++;
    public int GetNextBattleId() => _nextBattleId++;
    public int GetNextBattleDeckId() => _nextBattleDeckId++;
    public int GetNextAccountId() => _nextAccountId++;
    public int GetNextPlayerQuestId() => _nextPlayerQuestId++;
    public int GetNextScenarioProgressId() => _nextScenarioProgressId++;

    public void SynchronizeRuntimeIdCounters()
    {
        _nextCharacterTalentId = CharacterTalents.Select(t=>t.Id).DefaultIfEmpty().Max()+1;
        _nextLogEntryId = SessionLogEntries.Select(t=>t.Id).DefaultIfEmpty().Max()+1;
        _nextPlayerQuestId = PlayerQuests.Select(t=>t.Id).DefaultIfEmpty().Max()+1;
        _nextScenarioProgressId = ScenarioProgresses.Select(t=>t.Id).DefaultIfEmpty().Max()+1;
        _nextCharacterId = Math.Max(_nextCharacterId, Characters.Select(x => x.Id).DefaultIfEmpty().Max() + 1);
        _nextGameSessionId = GameSessions.Select(s => s.Id).DefaultIfEmpty().Max() + 1;
        _nextDeckId = Decks.Select(d => d.Id).DefaultIfEmpty().Max() + 1;
        _nextBattleDeckId = BattleDecks.Select(d => d.Id).DefaultIfEmpty().Max() + 1;
        _nextBattleId = Battles.Select(b => b.Id).Concat(GameSessions.SelectMany(s => s.ExperienceRewardedBattleIds)).DefaultIfEmpty().Max() + 1;
        _nextAccountId = Math.Max(_nextAccountId, Accounts.Select(x => x.Id).DefaultIfEmpty().Max() + 1);
    }
}
