using PlayerAnalytics.Application.DTOs;
using PlayerAnalytics.Application.Interfaces;

namespace PlayerAnalytics.Application.Services;

public class AnalyticsService
{
    private readonly IPlayerRepository _players;
    private readonly ISessionRepository _sessions;
    private readonly ICacheService _cache;

    public AnalyticsService(IPlayerRepository players, ISessionRepository sessions, ICacheService cache)
    {
        _players = players;
        _sessions = sessions;
        _cache = cache;
    }

    public async Task<IEnumerable<LeaderboardEntry>> GetLeaderboardAsync(int limit = 10)
    {
        var cacheKey = $"leaderboard:top:{limit}";
        var cached = await _cache.GetAsync<IEnumerable<LeaderboardEntry>>(cacheKey);
        if (cached is not null) return cached;

        var players = await _players.GetAllAsync();
        var entries = new List<LeaderboardEntry>();

        foreach (var player in players)
        {
            var sessions = (await _sessions.GetByPlayerIdAsync(player.Id)).ToList();
            if (!sessions.Any()) continue;

            entries.Add(new LeaderboardEntry(
                PlayerId: player.Id,
                Username: player.Username,
                TotalWagered: sessions.Sum(s => s.TotalWagered),
                TotalWon: sessions.Sum(s => s.TotalWon),
                NetResult: sessions.Sum(s => s.NetResult),
                SessionCount: sessions.Count));
        }

        var leaderboard = entries
            .OrderByDescending(e => e.TotalWagered)
            .Take(limit)
            .ToList();

        await _cache.SetAsync(cacheKey, leaderboard, TimeSpan.FromMinutes(5));
        return leaderboard;
    }
}
