using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using DnDGame.Domain.Engine.Models;
using DnDGame.Domain.Engine.Effects;
using DnDGame.Domain.Entities.Game;
using DnDGame.Domain.Entities.Shop;
using DnDGame.Domain.Entities.Skills;
using DnDGame.Domain.Entities.Accounts;
using DnDGame.Domain.Entities.Characters;

namespace DnDGame.MockData;

/// <summary>
/// Small JSON persistence adapter for user-created accounts and characters.
/// Reference seed data remains in code; this file is deliberately a temporary
/// replacement for a database during the prototype phase.
/// </summary>
public sealed class JsonPlayerProfileStore
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        TypeInfoResolver = new DefaultJsonTypeInfoResolver { Modifiers = { ConfigureArena } },
        PropertyNameCaseInsensitive = true
    };

    private static void ConfigureArena(JsonTypeInfo info)
    {
        if (info.Type == typeof(ActiveEffect))
            info.PolymorphismOptions = new JsonPolymorphismOptions
            {
                DerivedTypes = {
                    new(typeof(BurnEffect), "burn"), new(typeof(PoisonEffect), "poison"),
                    new(typeof(StrengthEffect), "strength"), new(typeof(DefenseUpEffect), "defense"),
                    new(typeof(WeakEffect), "weak"), new(typeof(VulnerableEffect), "vulnerable")
                }
            };

        // Persist foreign keys instead of hydrated navigation graphs.
        foreach (var property in info.Properties)
            if ((info.Type == typeof(GameSession) && property.Name is "PlayerCharacter" or "Adventure" or "CurrentNode" or "LogEntries")
                || (info.Type == typeof(Battle) && property.Name is "GameSession" or "Enemy")
                || (info.Type == typeof(BattleDeck) && property.Name == "Deck"))
                property.ShouldSerialize = (_, _) => false;
    }

    private readonly object _sync = new();
    private readonly string _filePath;

    public JsonPlayerProfileStore(string filePath)
    {
        _filePath = filePath;
    }

    public void Load(InMemoryGameDataStore store)
    {
        ArgumentNullException.ThrowIfNull(store);
        lock (_sync)
        {
            if (!File.Exists(_filePath))
                return;

            var json = File.ReadAllText(_filePath);
            var document = JsonSerializer.Deserialize<PlayerProfilesDocument>(json, SerializerOptions)
                ?? new PlayerProfilesDocument();

            store.Accounts.AddRange(document.Accounts.Select(ToAccount));
            store.Characters.AddRange(document.Characters.Select(ToCharacter));
            store.CharacterSkillUnlocks.AddRange(document.Skills);
            store.CharacterInventoryEntries.AddRange(document.Inventory);
            store.GameSessions.AddRange(document.Sessions);
            store.Battles.AddRange(document.Battles);
            store.Decks.AddRange(document.Decks);
            foreach (var card in document.Decks.SelectMany(d => d.Cards))
                if (!store.Cards.Any(c => c.Id == card.Id)) store.Cards.Add(card);
            foreach (var deck in document.BattleDecks)
            {
                deck.Deck = store.Decks.Single(d => d.Id == deck.DeckId);
                store.BattleDecks.Add(deck);
            }
            store.SynchronizeRuntimeIdCounters();
        }
    }

    public void Save(InMemoryGameDataStore store)
    {
        ArgumentNullException.ThrowIfNull(store);
        lock (_sync)
        {
            var directory = Path.GetDirectoryName(_filePath);
            if (!string.IsNullOrWhiteSpace(directory))
                Directory.CreateDirectory(directory);

            var sessions = store.GameSessions.Where(s => s.IsArenaSession).ToList();
            var sessionIds = sessions.Select(s => s.Id).ToHashSet();
            var battles = store.Battles.Where(b => sessionIds.Contains(b.GameSessionId) && b.Arena != null
                && b.Status == Domain.Enums.GameSessionStatus.InProgress).ToList();
            var battleIds = battles.Select(b => b.Id).ToHashSet();
            var document = new PlayerProfilesDocument
            {
                Sessions = sessions, Battles = battles,
                BattleDecks = store.BattleDecks.Where(d => battleIds.Contains(d.BattleId)).ToList(),
                Decks = store.Decks.Where(d => d.Name.StartsWith("Arena class ")).ToList(),
                Skills = store.CharacterSkillUnlocks, Inventory = store.CharacterInventoryEntries,
                Accounts = store.Accounts.Select(ToSnapshot).ToList(),
                Characters = store.Characters.Select(ToSnapshot).ToList()
            };
            var temporaryPath = _filePath + ".tmp";
            File.WriteAllText(temporaryPath, JsonSerializer.Serialize(document, SerializerOptions));
            File.Move(temporaryPath, _filePath, overwrite: true);
        }
    }

    private static Account ToAccount(AccountSnapshot source) => new()
    {
        Id = source.Id,
        Username = source.Username,
        Email = source.Email,
        PasswordHash = source.PasswordHash,
        CreatedAt = source.CreatedAt,
        CharacterId = source.CharacterId
    };

    private static PlayerCharacter ToCharacter(CharacterSnapshot source) => new()
    {
        Id = source.Id,
        OwnerId = source.OwnerId,
        Name = source.Name,
        RaceId = source.RaceId,
        ClassId = source.ClassId,
        MaxHealth = source.MaxHealth,
        CurrentHealth = source.CurrentHealth,
        Strength = source.Strength,
        Dexterity = source.Dexterity,
        Intelligence = source.Intelligence,
        Charisma = source.Charisma,
        Level = source.Level,
        CurrentXp = source.CurrentXp,
        Gold = source.Gold,
        SkillPoints = source.SkillPoints,
        CreatedAt = source.CreatedAt
    };

    private static AccountSnapshot ToSnapshot(Account account) => new()
    {
        Id = account.Id,
        Username = account.Username,
        Email = account.Email,
        PasswordHash = account.PasswordHash,
        CreatedAt = account.CreatedAt,
        CharacterId = account.CharacterId
    };

    private static CharacterSnapshot ToSnapshot(PlayerCharacter character) => new()
    {
        Id = character.Id,
        OwnerId = character.OwnerId,
        Name = character.Name,
        RaceId = character.RaceId,
        ClassId = character.ClassId,
        MaxHealth = character.MaxHealth,
        CurrentHealth = character.CurrentHealth,
        Strength = character.Strength,
        Dexterity = character.Dexterity,
        Intelligence = character.Intelligence,
        Charisma = character.Charisma,
        Level = character.Level,
        CurrentXp = character.CurrentXp,
        Gold = character.Gold,
        SkillPoints = character.SkillPoints,
        CreatedAt = character.CreatedAt
    };

    private sealed class PlayerProfilesDocument
    {
        public List<GameSession> Sessions { get; set; } = [];
        public List<Battle> Battles { get; set; } = [];
        public List<Deck> Decks { get; set; } = [];
        public List<BattleDeck> BattleDecks { get; set; } = [];
        public List<CharacterSkillUnlock> Skills { get; set; } = [];
        public List<CharacterInventoryEntry> Inventory { get; set; } = [];
        public List<AccountSnapshot> Accounts { get; set; } = new();
        public List<CharacterSnapshot> Characters { get; set; } = new();
    }

    private sealed class AccountSnapshot
    {
        public int Id { get; set; }
        public string Username { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string PasswordHash { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public int? CharacterId { get; set; }
    }

    private sealed class CharacterSnapshot
    {
        public int Id { get; set; }
        public string OwnerId { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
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
        public int Gold { get; set; }
        public int SkillPoints { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
