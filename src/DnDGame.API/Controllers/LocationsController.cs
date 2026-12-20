using DnDGame.API.Services;
using Microsoft.AspNetCore.Authorization;
using DnDGame.BusinessLayer.Dtos.Locations;
using DnDGame.BusinessLayer.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace DnDGame.API.Controllers;

/// <summary>
/// Location catalog, player route and travel endpoints.
/// </summary>
[ApiController]
[Authorize]
[Route("api/locations")]
public class LocationsController : ControllerBase
{
    private readonly ILocationProgressionService _locationProgressionService;

    public LocationsController(ILocationProgressionService locationProgressionService)
    {
        _locationProgressionService = locationProgressionService;
    }

    [AllowAnonymous]
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<LocationSummaryDto>>> GetAll()
    {
        var result = await _locationProgressionService.GetAllLocationsAsync();
        return Ok(result);
    }

    [AllowAnonymous]
    [HttpGet("{locationId:int}")]
    public async Task<ActionResult<LocationDetailsDto>> GetDetails(int locationId)
    {
        var result = await _locationProgressionService.GetLocationDetailsAsync(locationId);
        return Ok(result);
    }

    [HttpGet("{locationId:int}/enemies")]
    public async Task<ActionResult<IReadOnlyList<LocationEnemyDto>>> GetEnemies(int locationId, [FromQuery] int playerId)
    {
        if (!User.OwnsPlayer(playerId)) return NotFound();

        var result = await _locationProgressionService.GetLocationEnemiesAsync(locationId, playerId);
        return Ok(result);
    }

    [HttpPost("travel")]
    public async Task<ActionResult<TravelToLocationResultDto>> Travel([FromBody] TravelToLocationRequestDto request)
    {
        if (!User.OwnsPlayer(request.PlayerId)) return NotFound();

        var result = await _locationProgressionService.TravelToLocationAsync(request);
        return Ok(result);
    }

    [HttpGet("player/{playerId:int}/route")]
    public async Task<ActionResult<IReadOnlyList<LocationRouteStepDto>>> GetPlayerRoute(int playerId)
    {
        if (!User.OwnsPlayer(playerId)) return NotFound();

        var result = await _locationProgressionService.GetPlayerRouteAsync(playerId);
        return Ok(result);
    }

    [HttpGet("player/{playerId:int}")]
    public async Task<ActionResult<IReadOnlyList<LocationStatusDto>>> GetPlayerLocations(int playerId)
    {
        if (!User.OwnsPlayer(playerId)) return NotFound();

        var result = await _locationProgressionService.GetPlayerLocationStatusesAsync(playerId);
        return Ok(result);
    }
}
