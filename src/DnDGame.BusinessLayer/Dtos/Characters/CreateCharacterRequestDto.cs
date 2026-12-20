namespace DnDGame.BusinessLayer.Dtos.Characters;

public class CreateCharacterRequestDto
{
    public string Name { get; set; } = string.Empty;
    public int RaceId { get; set; }
    public int ClassId { get; set; }
}
