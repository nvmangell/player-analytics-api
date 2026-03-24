using Microsoft.AspNetCore.Mvc;
using PlayerAnalytics.Application.DTOs;
using PlayerAnalytics.Application.Services;

namespace PlayerAnalytics.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class AnalyticsController : ControllerBase
{
    private readonly AnalyticsService _analyticsService;

    public AnalyticsController(AnalyticsService analyticsService) => _analyticsService = analyticsService;

    /// <summary>Returns the top players ranked by total wagered. Results cached for 5 minutes.</summary>
    [HttpGet("leaderboard")]
    [ProducesResponseType(typeof(IEnumerable<LeaderboardEntry>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetLeaderboard([FromQuery] int limit = 10)
    {
        if (limit < 1 || limit > 100) limit = 10;
        var leaderboard = await _analyticsService.GetLeaderboardAsync(limit);
        return Ok(leaderboard);
    }
}
