using DnDGame.API.Services;
using Microsoft.AspNetCore.Authorization;
using DnDGame.BusinessLayer.Dtos.Progression;
using DnDGame.BusinessLayer.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace DnDGame.API.Controllers;

/// <summary>Reports progression earned by the signed-in character.</summary>
[ApiController]
[Authorize]
[Route("api/progression")]
public class ProgressionController : ControllerBase
{
    private readonly IProgressionService _progressionService;

    public ProgressionController(IProgressionService progressionService)
    {
        _progressionService = progressionService;
    }

    [HttpGet("{playerId:int}")]
    public async Task<ActionResult<CharacterProgressionDto>> Get(int playerId)
    {
        if (!User.OwnsPlayer(playerId)) return NotFound();

        var result = await _progressionService.GetProgressionAsync(playerId);
        return Ok(result);
    }
}
