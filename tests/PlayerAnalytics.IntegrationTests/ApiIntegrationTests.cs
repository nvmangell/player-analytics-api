using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PlayerAnalytics.Application.DTOs;
using PlayerAnalytics.Infrastructure.Persistence;

namespace PlayerAnalytics.IntegrationTests;

public class ApiIntegrationTests : IClassFixture<WebApplicationFactory<Program>>, IDisposable
{
    private readonly HttpClient _client;
    private readonly SqliteConnection _connection;

    public ApiIntegrationTests(WebApplicationFactory<Program> factory)
    {
        // Keep a named in-memory SQLite connection open for the test lifetime
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();

        _client = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(DbContextOptions<AppDbContext>));
                if (descriptor != null) services.Remove(descriptor);

                services.AddDbContext<AppDbContext>(options =>
                    options.UseSqlite(_connection));
            });
        }).CreateClient();
    }

    public void Dispose() => _connection.Dispose();

    [Fact]
    public async Task HealthCheck_ReturnsOk()
    {
        var response = await _client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task CreatePlayer_ValidRequest_Returns201()
    {
        var response = await _client.PostAsJsonAsync("/api/players",
            new CreatePlayerRequest("testplayer", "test@example.com"));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var player = await response.Content.ReadFromJsonAsync<PlayerResponse>();
        Assert.NotNull(player);
        Assert.Equal("testplayer", player.Username);
    }

    [Fact]
    public async Task GetPlayer_NonExistent_Returns404()
    {
        var response = await _client.GetAsync($"/api/players/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task FullSessionLifecycle_CreatePlayerStartEndSession_Succeeds()
    {
        // Create player
        var createResp = await _client.PostAsJsonAsync("/api/players",
            new CreatePlayerRequest("lifecycle_user", "lifecycle@example.com"));
        var player = await createResp.Content.ReadFromJsonAsync<PlayerResponse>();
        Assert.NotNull(player);

        // Start session
        var startResp = await _client.PostAsJsonAsync("/api/sessions/start",
            new StartSessionRequest(player.Id, "default-game-v1"));
        Assert.Equal(HttpStatusCode.Created, startResp.StatusCode);
        var session = await startResp.Content.ReadFromJsonAsync<SessionResponse>();
        Assert.NotNull(session);
        Assert.Equal("Active", session.Status);

        // Ingest spins
        var spins = new IngestSpinsRequest(session.Id, new[]
        {
            new SpinEventDto(1.0, 2.5, false, DateTime.UtcNow),
            new SpinEventDto(1.0, 0.0, false, DateTime.UtcNow),
            new SpinEventDto(1.0, 5.0, true,  DateTime.UtcNow),
        });
        var spinResp = await _client.PostAsJsonAsync("/api/sessions/spins", spins);
        Assert.Equal(HttpStatusCode.OK, spinResp.StatusCode);
        var afterSpins = await spinResp.Content.ReadFromJsonAsync<SessionResponse>();
        Assert.Equal(3, afterSpins!.SpinCount);
        Assert.Equal(3.0, afterSpins.TotalWagered);
        Assert.Equal(7.5, afterSpins.TotalWon);

        // End session
        var endResp = await _client.PostAsJsonAsync("/api/sessions/end", new EndSessionRequest(session.Id));
        Assert.Equal(HttpStatusCode.OK, endResp.StatusCode);
        var ended = await endResp.Content.ReadFromJsonAsync<SessionResponse>();
        Assert.Equal("Ended", ended!.Status);
    }
}
