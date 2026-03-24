using PlayerAnalytics.Application.DTOs;
using PlayerAnalytics.Application.Interfaces;
using PlayerAnalytics.Domain.Entities;

namespace PlayerAnalytics.Application.Services;

public class SessionService
{
    private readonly ISessionRepository _sessions;
    private readonly IPlayerRepository _players;
    private readonly ICacheService _cache;

    public SessionService(ISessionRepository sessions, IPlayerRepository players, ICacheService cache)
    {
        _sessions = sessions;
        _players = players;
        _cache = cache;
    }

    public async Task<SessionResponse> StartAsync(StartSessionRequest request)
    {
        if (!await _players.ExistsAsync(request.PlayerId))
            throw new KeyNotFoundException($"Player {request.PlayerId} not found");

        var session = new Session
        {
            Id = Guid.NewGuid(),
            PlayerId = request.PlayerId,
            GameId = request.GameId,
            StartedAt = DateTime.UtcNow,
            Status = SessionStatus.Active
        };

        await _sessions.CreateAsync(session);
        await InvalidatePlayerCache(request.PlayerId);
        return MapToResponse(session);
    }

    public async Task<SessionResponse> EndAsync(EndSessionRequest request)
    {
        var session = await _sessions.GetByIdAsync(request.SessionId)
            ?? throw new KeyNotFoundException($"Session {request.SessionId} not found");

        if (session.Status == SessionStatus.Ended)
            throw new InvalidOperationException("Session has already ended");

        session.EndedAt = DateTime.UtcNow;
        session.Status = SessionStatus.Ended;

        await _sessions.UpdateAsync(session);
        await InvalidatePlayerCache(session.PlayerId);
        return MapToResponse(session);
    }

    public async Task<SessionResponse> IngestSpinsAsync(IngestSpinsRequest request)
    {
        var session = await _sessions.GetByIdAsync(request.SessionId)
            ?? throw new KeyNotFoundException($"Session {request.SessionId} not found");

        if (session.Status == SessionStatus.Ended)
            throw new InvalidOperationException("Cannot add spins to an ended session");

        var events = request.Spins.Select(s => new SpinEvent
        {
            Id = Guid.NewGuid(),
            SessionId = session.Id,
            BetAmount = s.BetAmount,
            WinAmount = s.WinAmount,
            IsBonusTrigger = s.IsBonusTrigger,
            OccurredAt = s.OccurredAt
        }).ToList();

        session.TotalWagered += events.Sum(e => e.BetAmount);
        session.TotalWon += events.Sum(e => e.WinAmount);
        session.SpinCount += events.Count;

        await _sessions.AddSpinEventsAsync(session.Id, events);
        await _sessions.UpdateAsync(session);
        await InvalidatePlayerCache(session.PlayerId);
        return MapToResponse(session);
    }

    public async Task<SessionResponse?> GetByIdAsync(Guid id)
    {
        var session = await _sessions.GetByIdAsync(id);
        return session is null ? null : MapToResponse(session);
    }

    private async Task InvalidatePlayerCache(Guid playerId) =>
        await _cache.RemoveAsync($"analytics:player:{playerId}");

    private static SessionResponse MapToResponse(Session s) => new(
        Id: s.Id,
        PlayerId: s.PlayerId,
        GameId: s.GameId,
        StartedAt: s.StartedAt,
        EndedAt: s.EndedAt,
        Status: s.Status.ToString(),
        TotalWagered: s.TotalWagered,
        TotalWon: s.TotalWon,
        NetResult: s.NetResult,
        SpinCount: s.SpinCount,
        DurationMinutes: s.Duration?.TotalMinutes);
}
