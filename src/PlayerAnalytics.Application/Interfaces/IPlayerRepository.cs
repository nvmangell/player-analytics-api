using PlayerAnalytics.Domain.Entities;

namespace PlayerAnalytics.Application.Interfaces;

public interface IPlayerRepository
{
    Task<Player?> GetByIdAsync(Guid id);
    Task<IEnumerable<Player>> GetAllAsync();
    Task<Player> CreateAsync(Player player);
    Task<bool> ExistsAsync(Guid id);
}
