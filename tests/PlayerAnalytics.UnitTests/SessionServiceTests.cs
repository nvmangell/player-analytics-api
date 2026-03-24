using NSubstitute;
using PlayerAnalytics.Application.DTOs;
using PlayerAnalytics.Application.Interfaces;
using PlayerAnalytics.Application.Services;
using PlayerAnalytics.Domain.Entities;

namespace PlayerAnalytics.UnitTests;

public class SessionServiceTests
{
    private readonly ISessionRepository _sessions = Substitute.For<ISessionRepository>();
    private readonly IPlayerRepository _players = Substitute.For<IPlayerRepository>();
    private readonly ICacheService _cache = Substitute.For<ICacheService>();
    private readonly SessionService _sut;

    public SessionServiceTests()
    {
        _sut = new SessionService(_sessions, _players, _cache);
    }

    [Fact]
    public async Task StartAsync_ValidPlayer_CreatesSession()
    {
        var playerId = Guid.NewGuid();
        _players.ExistsAsync(playerId).Returns(true);
        _sessions.CreateAsync(Arg.Any<Session>()).Returns(x => x.Arg<Session>());

        var result = await _sut.StartAsync(new StartSessionRequest(playerId, "default-game-v1"));

        Assert.Equal(playerId, result.PlayerId);
        Assert.Equal("Active", result.Status);
        Assert.Equal("default-game-v1", result.GameId);
        await _sessions.Received(1).CreateAsync(Arg.Any<Session>());
    }

    [Fact]
    public async Task StartAsync_PlayerNotFound_ThrowsKeyNotFoundException()
    {
        _players.ExistsAsync(Arg.Any<Guid>()).Returns(false);

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            _sut.StartAsync(new StartSessionRequest(Guid.NewGuid(), "game")));
    }

    [Fact]
    public async Task EndAsync_ActiveSession_SetsEndedStatus()
    {
        var session = new Session
        {
            Id = Guid.NewGuid(),
            PlayerId = Guid.NewGuid(),
            GameId = "test-game",
            StartedAt = DateTime.UtcNow.AddMinutes(-10),
            Status = SessionStatus.Active
        };
        _sessions.GetByIdAsync(session.Id).Returns(session);
        _sessions.UpdateAsync(Arg.Any<Session>()).Returns(x => x.Arg<Session>());

        var result = await _sut.EndAsync(new EndSessionRequest(session.Id));

        Assert.Equal("Ended", result.Status);
        Assert.NotNull(result.EndedAt);
    }

    [Fact]
    public async Task EndAsync_AlreadyEndedSession_ThrowsInvalidOperationException()
    {
        var session = new Session { Id = Guid.NewGuid(), Status = SessionStatus.Ended };
        _sessions.GetByIdAsync(session.Id).Returns(session);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _sut.EndAsync(new EndSessionRequest(session.Id)));
    }

    [Fact]
    public async Task IngestSpinsAsync_ValidSession_UpdatesTotals()
    {
        var session = new Session
        {
            Id = Guid.NewGuid(),
            PlayerId = Guid.NewGuid(),
            Status = SessionStatus.Active,
            TotalWagered = 0,
            TotalWon = 0,
            SpinCount = 0
        };
        _sessions.GetByIdAsync(session.Id).Returns(session);
        _sessions.UpdateAsync(Arg.Any<Session>()).Returns(x => x.Arg<Session>());

        var spins = new List<SpinEventDto>
        {
            new(BetAmount: 1.0, WinAmount: 2.5, IsBonusTrigger: false, OccurredAt: DateTime.UtcNow),
            new(BetAmount: 1.0, WinAmount: 0.0, IsBonusTrigger: false, OccurredAt: DateTime.UtcNow),
        };

        var result = await _sut.IngestSpinsAsync(new IngestSpinsRequest(session.Id, spins));

        Assert.Equal(2.0, result.TotalWagered);
        Assert.Equal(2.5, result.TotalWon);
        Assert.Equal(2, result.SpinCount);
    }

    [Fact]
    public async Task IngestSpinsAsync_EndedSession_ThrowsInvalidOperationException()
    {
        var session = new Session { Id = Guid.NewGuid(), Status = SessionStatus.Ended };
        _sessions.GetByIdAsync(session.Id).Returns(session);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _sut.IngestSpinsAsync(new IngestSpinsRequest(session.Id, [])));
    }
}
