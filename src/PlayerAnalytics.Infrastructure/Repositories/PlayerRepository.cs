using Microsoft.EntityFrameworkCore;
using PlayerAnalytics.Application.Interfaces;
using PlayerAnalytics.Domain.Entities;
using PlayerAnalytics.Infrastructure.Persistence;

namespace PlayerAnalytics.Infrastructure.Repositories;

public class PlayerRepository : IPlayerRepository
{
    private readonly AppDbContext _db;

    public PlayerRepository(AppDbContext db) => _db = db;

    public async Task<Player?> GetByIdAsync(Guid id) =>
        await _db.Players.FindAsync(id);

    public async Task<IEnumerable<Player>> GetAllAsync() =>
        await _db.Players.Where(p => p.IsActive).ToListAsync();

    public async Task<Player> CreateAsync(Player player)
    {
        _db.Players.Add(player);
        await _db.SaveChangesAsync();
        return player;
    }

    public async Task<bool> ExistsAsync(Guid id) =>
        await _db.Players.AnyAsync(p => p.Id == id);
}
