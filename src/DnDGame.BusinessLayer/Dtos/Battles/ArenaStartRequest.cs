namespace DnDGame.BusinessLayer.Dtos.Battles;

public sealed class ArenaStartRequest
{
    public int RaceId { get; set; } = 1;
    public int ClassId { get; set; } = 2;
    public int? EnemyId { get; set; }
    public int? LocationId { get; set; }
}
