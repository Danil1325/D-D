namespace DnDGame.BusinessLayer.Dtos.Battles;

public sealed class ArenaStartRequest
{
    [System.ComponentModel.DataAnnotations.Range(1, 2)]
    public int? ReplaceBattleId { get; set; }
    public int RulesVersion { get; set; } = 1;
    public int RaceId { get; set; } = 1;
    public int ClassId { get; set; } = 2;
    public int? EnemyId { get; set; }
    public int? ArenaLocationId { get; set; }
    public int? LocationId { get; set; }
}
