using Microsoft.AspNetCore.Mvc;
using PlayerAnalytics.Application.DTOs;
using PlayerAnalytics.Application.Services;

namespace PlayerAnalytics.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class SessionsController : ControllerBase
{
    private readonly SessionService _sessionService;

    public SessionsController(SessionService sessionService) => _sessionService = sessionService;

    /// <summary>Starts a new game session for a player.</summary>
    [HttpPost("start")]
    [ProducesResponseType(typeof(SessionResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Start([FromBody] StartSessionRequest request)
    {
        try
        {
            var session = await _sessionService.StartAsync(request);
            return CreatedAtAction(nameof(GetById), new { id = session.Id }, session);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
    }

    /// <summary>Ends an active session.</summary>
    [HttpPost("end")]
    [ProducesResponseType(typeof(SessionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> End([FromBody] EndSessionRequest request)
    {
        try
        {
            var session = await _sessionService.EndAsync(request);
            return Ok(session);
        }
        catch (KeyNotFoundException ex) { return NotFound(new { error = ex.Message }); }
        catch (InvalidOperationException ex) { return Conflict(new { error = ex.Message }); }
    }

    /// <summary>Ingests a batch of spin events into an active session.</summary>
    [HttpPost("spins")]
    [ProducesResponseType(typeof(SessionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> IngestSpins([FromBody] IngestSpinsRequest request)
    {
        try
        {
            var session = await _sessionService.IngestSpinsAsync(request);
            return Ok(session);
        }
        catch (KeyNotFoundException ex) { return NotFound(new { error = ex.Message }); }
        catch (InvalidOperationException ex) { return Conflict(new { error = ex.Message }); }
    }

    /// <summary>Returns a session by ID.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(SessionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id)
    {
        var session = await _sessionService.GetByIdAsync(id);
        return session is null ? NotFound() : Ok(session);
    }
}
