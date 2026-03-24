namespace PlayerAnalytics.Application.DTOs;

public record StartSessionRequest(Guid PlayerId, string GameId);

public record EndSessionRequest(Guid SessionId);

public record IngestSpinsRequest(
    Guid SessionId,
    IEnumerable<SpinEventDto> Spins);

public record SpinEventDto(
    double BetAmount,
    double WinAmount,
    bool IsBonusTrigger,
    DateTime OccurredAt);

public record SessionResponse(
    Guid Id,
    Guid PlayerId,
    string GameId,
    DateTime StartedAt,
    DateTime? EndedAt,
    string Status,
    double TotalWagered,
    double TotalWon,
    double NetResult,
    int SpinCount,
    double? DurationMinutes);

public record LeaderboardEntry(
    Guid PlayerId,
    string Username,
    double TotalWagered,
    double TotalWon,
    double NetResult,
    int SessionCount);
