using DnDGame.Domain.Entities.Accounts;
using DnDGame.Domain.Entities.Characters;
using DnDGame.MockData;

namespace DnDGame.Tests.MockData;

public class JsonPlayerProfileStoreTests
{
    [Fact]
    public void SaveAndLoad_PreservesAccountsCharactersAndTheirLink()
    {
        var filePath = Path.Combine(Path.GetTempPath(), $"dnd-profiles-{Guid.NewGuid():N}.json");
        try
        {
            var source = new InMemoryGameDataStore();
            source.Accounts.Add(new Account
            {
                Id = 4,
                Username = "aria",
                Email = "aria@example.com",
                PasswordHash = "hashed-password",
                CharacterId = 8,
                CreatedAt = new DateTime(2026, 9, 21, 0, 0, 0, DateTimeKind.Utc)
            });
            source.Characters.Add(new PlayerCharacter
            {
                Id = 8,
                OwnerId = "4",
                Name = "Aria",
                RaceId = 2,
                ClassId = 3,
                MaxHealth = 17,
                CurrentHealth = 17,
                Level = 2
            });
            var persistence = new JsonPlayerProfileStore(filePath);
            persistence.Save(source);

            var restored = new InMemoryGameDataStore();
            persistence.Load(restored);

            var account = Assert.Single(restored.Accounts);
            var character = Assert.Single(restored.Characters);
            Assert.Equal(8, account.CharacterId);
            Assert.Equal("hashed-password", account.PasswordHash);
            Assert.Equal("4", character.OwnerId);
            Assert.Equal("Aria", character.Name);
            Assert.Equal(5, restored.GetNextAccountId());
            Assert.Equal(9, restored.GetNextCharacterId());
        }
        finally
        {
            if (File.Exists(filePath))
                File.Delete(filePath);
        }
    }
}
