# player-analytics-api

A RESTful API for player session tracking and behavioral analytics in gaming applications. Handles the full session lifecycle — start, spin ingestion, end — and exposes aggregated per-player and leaderboard analytics with Redis caching.

Built with clean architecture, integration tests, structured logging, and Docker support.

![CI](https://github.com/nvmangell/player-analytics-api/actions/workflows/ci.yml/badge.svg)

---

## What It Does

| Endpoint | Description |
|---|---|
| `POST /api/players` | Register a new player |
| `GET /api/players/{id}` | Get player by ID |
| `GET /api/players/{id}/analytics` | Aggregated stats — sessions, wagered, won, win rate, avg duration |
| `POST /api/sessions/start` | Start a game session |
| `POST /api/sessions/end` | End an active session |
| `POST /api/sessions/spins` | Ingest a batch of spin events |
| `GET /api/sessions/{id}` | Get session by ID |
| `GET /api/analytics/leaderboard` | Top players by total wagered (paginated) |
| `GET /health` | Health check |

Analytics endpoints are cached in Redis with a 5-minute TTL. Cache is invalidated on session writes.

---

## Quick Start

**Prerequisites:** [.NET 9 SDK](https://dotnet.microsoft.com/download)

```bash
git clone https://github.com/nvmangell/player-analytics-api
cd player-analytics-api
dotnet run --project src/PlayerAnalytics.Api

# Swagger UI at https://localhost:5001/swagger
```

**With Docker (includes Redis):**
```bash
docker-compose up
```

---

## Example Usage

```bash
# Register a player
curl -X POST https://localhost:5001/api/players \
  -H "Content-Type: application/json" \
  -d '{"username": "angel", "email": "angel@example.com"}'

# Start a session
curl -X POST https://localhost:5001/api/sessions/start \
  -H "Content-Type: application/json" \
  -d '{"playerId": "<player-id>", "gameId": "default-game-v1"}'

# Ingest spins
curl -X POST https://localhost:5001/api/sessions/spins \
  -H "Content-Type: application/json" \
  -d '{
    "sessionId": "<session-id>",
    "spins": [
      {"betAmount": 1.0, "winAmount": 2.5, "isBonusTrigger": false, "occurredAt": "2024-01-15T10:00:00Z"},
      {"betAmount": 1.0, "winAmount": 0.0, "isBonusTrigger": false, "occurredAt": "2024-01-15T10:00:05Z"}
    ]
  }'

# Get player analytics
curl https://localhost:5001/api/players/<player-id>/analytics
```

**Sample analytics response:**
```json
{
  "playerId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "username": "angel",
  "totalSessions": 12,
  "activeSessions": 1,
  "totalWagered": 4820.00,
  "totalWon": 4621.50,
  "netResult": -198.50,
  "totalSpins": 4820,
  "averageSessionDurationMinutes": 18.4,
  "winRate": 0.9588,
  "lastSessionAt": "2024-01-15T10:00:00Z"
}
```

---

## Architecture

```
PlayerAnalytics.Api          Controllers, middleware, DI wiring
    └── PlayerAnalytics.Application   Services, DTOs, repository interfaces
            └── PlayerAnalytics.Domain        Entities (Player, Session, SpinEvent)
    └── PlayerAnalytics.Infrastructure  EF Core, Redis cache, repositories
```

**Caching strategy:** Analytics and leaderboard queries are read-heavy. Redis caches results with a 5-minute TTL. Any session write (start, end, spin ingest) invalidates the affected player's analytics cache key. If Redis is unavailable, the app falls back to an in-process memory cache automatically.

**Database:** SQLite by default (zero-config, file-based). Connection string in `appsettings.json` — swap to SQL Server or PostgreSQL by changing the provider in `Program.cs`.

---

## Testing

```bash
dotnet test
```

- **Unit tests** (11) — service layer with mocked repositories via NSubstitute
- **Integration tests** (4) — full HTTP stack using `WebApplicationFactory` with in-memory SQLite

Integration test coverage:
- Health check
- Player creation → 201
- Non-existent player → 404
- Full lifecycle: create player → start session → ingest spins → end session

---

## Tech Stack

| Layer | Technology |
|---|---|
| Framework | ASP.NET Core 9 |
| ORM | Entity Framework Core 9 |
| Database | SQLite (dev) / SQL Server or PostgreSQL (prod) |
| Cache | Redis via StackExchange.Redis (falls back to in-memory) |
| Logging | Serilog with request logging middleware |
| API Docs | Swashbuckle / Swagger UI |
| Tests | xUnit, NSubstitute, WebApplicationFactory |
| CI | GitHub Actions |
| Containers | Docker + docker-compose |

---

## Project Structure

```
player-analytics-api/
├── src/
│   ├── PlayerAnalytics.Api/           Controllers, middleware, Program.cs
│   ├── PlayerAnalytics.Application/   Services, DTOs, repository interfaces
│   ├── PlayerAnalytics.Domain/        Entities, enums
│   └── PlayerAnalytics.Infrastructure/ EF Core, Redis, repositories
├── tests/
│   ├── PlayerAnalytics.UnitTests/     Service layer tests (NSubstitute)
│   └── PlayerAnalytics.IntegrationTests/ Full HTTP tests (WebApplicationFactory)
├── docker-compose.yml
└── .github/workflows/ci.yml
```
