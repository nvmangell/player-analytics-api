namespace PlayerAnalytics.Application.DTOs;

public record CreatePlayerRequest(string Username, string Email);

public record PlayerResponse(
    Guid Id,
    string Username,
    string Email,
    DateTime RegisteredAt,
    bool IsActive);

public record PlayerAnalyticsResponse(
    Guid PlayerId,
    string Username,
    int TotalSessions,
    int ActiveSessions,
    double TotalWagered,
    double TotalWon,
    double NetResult,
    int TotalSpins,
    double AverageSessionDurationMinutes,
    double WinRate,
    DateTime? LastSessionAt);
