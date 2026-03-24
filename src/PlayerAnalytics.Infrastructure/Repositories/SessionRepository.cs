using Microsoft.EntityFrameworkCore;
using PlayerAnalytics.Application.Interfaces;
using PlayerAnalytics.Domain.Entities;
using PlayerAnalytics.Infrastructure.Persistence;

namespace PlayerAnalytics.Infrastructure.Repositories;

public class SessionRepository : ISessionRepository
{
    private readonly AppDbContext _db;

    public SessionRepository(AppDbContext db) => _db = db;

    public async Task<Session?> GetByIdAsync(Guid id) =>
        await _db.Sessions.Include(s => s.SpinEvents).FirstOrDefaultAsync(s => s.Id == id);

    public async Task<IEnumerable<Session>> GetByPlayerIdAsync(Guid playerId) =>
        await _db.Sessions.Where(s => s.PlayerId == playerId).ToListAsync();

    public async Task<Session> CreateAsync(Session session)
    {
        _db.Sessions.Add(session);
        await _db.SaveChangesAsync();
        return session;
    }

    public async Task<Session> UpdateAsync(Session session)
    {
        _db.Sessions.Update(session);
        await _db.SaveChangesAsync();
        return session;
    }

    public async Task AddSpinEventsAsync(Guid sessionId, IEnumerable<SpinEvent> events)
    {
        _db.SpinEvents.AddRange(events);
        await _db.SaveChangesAsync();
    }
}
