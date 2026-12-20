namespace DnDGame.BusinessLayer.Dtos.Battles;

public sealed class RollCombatDiceRequest
{
    public bool[] Keep { get; set; } = new bool[3];
}
