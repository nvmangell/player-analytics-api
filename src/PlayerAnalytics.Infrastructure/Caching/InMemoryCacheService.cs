using System.Collections.Concurrent;
using PlayerAnalytics.Application.Interfaces;

namespace PlayerAnalytics.Infrastructure.Caching;

/// <summary>
/// In-memory cache fallback — used when Redis is unavailable (dev/test environments).
/// </summary>
public class InMemoryCacheService : ICacheService
{
    private readonly ConcurrentDictionary<string, (object Value, DateTime ExpiresAt)> _store = new();

    public Task<T?> GetAsync<T>(string key)
    {
        if (_store.TryGetValue(key, out var entry) && entry.ExpiresAt > DateTime.UtcNow)
            return Task.FromResult((T?)entry.Value);
        return Task.FromResult(default(T?));
    }

    public Task SetAsync<T>(string key, T value, TimeSpan? expiry = null)
    {
        var expiresAt = DateTime.UtcNow.Add(expiry ?? TimeSpan.FromMinutes(5));
        _store[key] = (value!, expiresAt);
        return Task.CompletedTask;
    }

    public Task RemoveAsync(string key)
    {
        _store.TryRemove(key, out _);
        return Task.CompletedTask;
    }
}
