using Microsoft.AspNetCore.Mvc;
using PlayerAnalytics.Application.DTOs;
using PlayerAnalytics.Application.Services;

namespace PlayerAnalytics.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class PlayersController : ControllerBase
{
    private readonly PlayerService _playerService;

    public PlayersController(PlayerService playerService) => _playerService = playerService;

    /// <summary>Creates a new player account.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(PlayerResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create([FromBody] CreatePlayerRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Email))
            return BadRequest("Username and email are required");

        var player = await _playerService.CreateAsync(request);
        return CreatedAtAction(nameof(GetById), new { id = player.Id }, player);
    }

    /// <summary>Returns a player by ID.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(PlayerResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id)
    {
        var player = await _playerService.GetByIdAsync(id);
        return player is null ? NotFound() : Ok(player);
    }

    /// <summary>Returns aggregated analytics for a player. Results cached for 5 minutes.</summary>
    [HttpGet("{id:guid}/analytics")]
    [ProducesResponseType(typeof(PlayerAnalyticsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetAnalytics(Guid id)
    {
        var analytics = await _playerService.GetAnalyticsAsync(id);
        return analytics is null ? NotFound() : Ok(analytics);
    }
}
