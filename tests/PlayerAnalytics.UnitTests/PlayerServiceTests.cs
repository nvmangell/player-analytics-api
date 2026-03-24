using NSubstitute;
using PlayerAnalytics.Application.DTOs;
using PlayerAnalytics.Application.Interfaces;
using PlayerAnalytics.Application.Services;
using PlayerAnalytics.Domain.Entities;

namespace PlayerAnalytics.UnitTests;

public class PlayerServiceTests
{
    private readonly IPlayerRepository _players = Substitute.For<IPlayerRepository>();
    private readonly ISessionRepository _sessions = Substitute.For<ISessionRepository>();
    private readonly ICacheService _cache = Substitute.For<ICacheService>();
    private readonly PlayerService _sut;

    public PlayerServiceTests()
    {
        _sut = new PlayerService(_players, _sessions, _cache);
    }

    [Fact]
    public async Task CreateAsync_ValidRequest_ReturnsPlayerResponse()
    {
        _players.CreateAsync(Arg.Any<Player>()).Returns(x => x.Arg<Player>());

        var result = await _sut.CreateAsync(new CreatePlayerRequest("angel", "angel@example.com"));

        Assert.Equal("angel", result.Username);
        Assert.Equal("angel@example.com", result.Email);
        Assert.True(result.IsActive);
        Assert.NotEqual(Guid.Empty, result.Id);
    }

    [Fact]
    public async Task GetByIdAsync_ExistingPlayer_ReturnsPlayer()
    {
        var player = new Player { Id = Guid.NewGuid(), Username = "angel", Email = "angel@example.com", IsActive = true, RegisteredAt = DateTime.UtcNow };
        _players.GetByIdAsync(player.Id).Returns(player);

        var result = await _sut.GetByIdAsync(player.Id);

        Assert.NotNull(result);
        Assert.Equal("angel", result.Username);
    }

    [Fact]
    public async Task GetByIdAsync_NonExistentPlayer_ReturnsNull()
    {
        _players.GetByIdAsync(Arg.Any<Guid>()).Returns((Player?)null);

        var result = await _sut.GetByIdAsync(Guid.NewGuid());

        Assert.Null(result);
    }

    [Fact]
    public async Task GetAnalyticsAsync_CacheHit_DoesNotQueryRepository()
    {
        var playerId = Guid.NewGuid();
        var cached = new PlayerAnalyticsResponse(playerId, "angel", 5, 0, 100, 95, -5, 100, 10, 0.95, DateTime.UtcNow);
        _cache.GetAsync<PlayerAnalyticsResponse>($"analytics:player:{playerId}").Returns(cached);

        var result = await _sut.GetAnalyticsAsync(playerId);

        Assert.Equal(cached, result);
        await _players.DidNotReceive().GetByIdAsync(Arg.Any<Guid>());
    }

    [Fact]
    public async Task GetAnalyticsAsync_PlayerNotFound_ReturnsNull()
    {
        _cache.GetAsync<PlayerAnalyticsResponse>(Arg.Any<string>()).Returns((PlayerAnalyticsResponse?)null);
        _players.GetByIdAsync(Arg.Any<Guid>()).Returns((Player?)null);

        var result = await _sut.GetAnalyticsAsync(Guid.NewGuid());

        Assert.Null(result);
    }
}
