using DnDGame.Domain.Entities.Characters;

namespace DnDGame.BusinessLayer.Dtos.Characters;

public class PlayerCharacterDto
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public int RaceId { get; init; }
    public int ClassId { get; init; }
    public int Level { get; init; }
    public int MaxHealth { get; init; }
    public int Strength { get; init; }
    public int Dexterity { get; init; }
    public int Intelligence { get; init; }
    public int Charisma { get; init; }

    public static PlayerCharacterDto FromDomain(PlayerCharacter character) => new()
    {
        Id = character.Id,
        Name = character.Name,
        RaceId = character.RaceId,
        ClassId = character.ClassId,
        Level = character.Level,
        MaxHealth = character.MaxHealth,
        Strength = character.Strength,
        Dexterity = character.Dexterity,
        Intelligence = character.Intelligence,
        Charisma = character.Charisma
    };
}
