using PlayerAnalytics.Application.DTOs;
using PlayerAnalytics.Application.Interfaces;
using PlayerAnalytics.Domain.Entities;

namespace PlayerAnalytics.Application.Services;

public class PlayerService
{
    private readonly IPlayerRepository _players;
    private readonly ISessionRepository _sessions;
    private readonly ICacheService _cache;

    public PlayerService(IPlayerRepository players, ISessionRepository sessions, ICacheService cache)
    {
        _players = players;
        _sessions = sessions;
        _cache = cache;
    }

    public async Task<PlayerResponse> CreateAsync(CreatePlayerRequest request)
    {
        var player = new Player
        {
            Id = Guid.NewGuid(),
            Username = request.Username,
            Email = request.Email,
            RegisteredAt = DateTime.UtcNow
        };

        await _players.CreateAsync(player);
        return MapToResponse(player);
    }

    public async Task<PlayerResponse?> GetByIdAsync(Guid id)
    {
        var player = await _players.GetByIdAsync(id);
        return player is null ? null : MapToResponse(player);
    }

    public async Task<PlayerAnalyticsResponse?> GetAnalyticsAsync(Guid playerId)
    {
        var cacheKey = $"analytics:player:{playerId}";
        var cached = await _cache.GetAsync<PlayerAnalyticsResponse>(cacheKey);
        if (cached is not null) return cached;

        var player = await _players.GetByIdAsync(playerId);
        if (player is null) return null;

        var sessions = (await _sessions.GetByPlayerIdAsync(playerId)).ToList();
        var endedSessions = sessions.Where(s => s.Status == SessionStatus.Ended).ToList();

        var analytics = new PlayerAnalyticsResponse(
            PlayerId: playerId,
            Username: player.Username,
            TotalSessions: sessions.Count,
            ActiveSessions: sessions.Count(s => s.Status == SessionStatus.Active),
            TotalWagered: sessions.Sum(s => s.TotalWagered),
            TotalWon: sessions.Sum(s => s.TotalWon),
            NetResult: sessions.Sum(s => s.NetResult),
            TotalSpins: sessions.Sum(s => s.SpinCount),
            AverageSessionDurationMinutes: endedSessions.Any()
                ? endedSessions.Average(s => s.Duration!.Value.TotalMinutes)
                : 0,
            WinRate: sessions.Sum(s => s.SpinCount) > 0
                ? sessions.Sum(s => s.TotalWon) / sessions.Sum(s => s.TotalWagered)
                : 0,
            LastSessionAt: sessions.MaxBy(s => s.StartedAt)?.StartedAt);

        await _cache.SetAsync(cacheKey, analytics, TimeSpan.FromMinutes(5));
        return analytics;
    }

    private static PlayerResponse MapToResponse(Player p) =>
        new(p.Id, p.Username, p.Email, p.RegisteredAt, p.IsActive);
}
