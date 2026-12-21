using System.Security.Claims;
using DnDGame.BusinessLayer.Dtos.Battles;
using DnDGame.API.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DnDGame.API.Controllers;

[ApiController]
[Authorize]
[Route("api/arena")]
public sealed class ArenaController(ArenaService arena) : ControllerBase
{
    [HttpPost("{battleId:int}/items/{itemId:int}")]
    public async Task<ActionResult<BattleStateDto>> UseItem(int battleId, int itemId) =>
        Ok(await arena.UseItemAsync(battleId, itemId));

    [HttpGet("saves")]
    public ActionResult<ArenaService.Save[]> Saves() =>
        Ok(arena.GetSaves(int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!)));

    [HttpGet("active")]
    public async Task<ActionResult<BattleStateDto>> GetActive()
    {
        var accountId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var battle = await arena.GetActiveAsync(accountId);
        return battle is null ? NoContent() : Ok(battle);
    }

    [HttpPost("start")]
    public async Task<ActionResult<BattleStateDto>> Start(ArenaStartRequest request) =>
        Ok(await arena.StartAsync(int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!), request));
}
