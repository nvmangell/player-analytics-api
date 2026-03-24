using PlayerAnalytics.Domain.Entities;

namespace PlayerAnalytics.Application.Interfaces;

public interface ISessionRepository
{
    Task<Session?> GetByIdAsync(Guid id);
    Task<IEnumerable<Session>> GetByPlayerIdAsync(Guid playerId);
    Task<Session> CreateAsync(Session session);
    Task<Session> UpdateAsync(Session session);
    Task AddSpinEventsAsync(Guid sessionId, IEnumerable<SpinEvent> events);
}
