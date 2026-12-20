using System.Text.Json;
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
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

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

            var document = new PlayerProfilesDocument
            {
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
        SkillPoints = character.SkillPoints,
        CreatedAt = character.CreatedAt
    };

    private sealed class PlayerProfilesDocument
    {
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
        public int SkillPoints { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
