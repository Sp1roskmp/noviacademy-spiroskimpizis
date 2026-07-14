using Microsoft.Extensions.Caching.Memory;
using WorldRank.Application.Interfaces;

namespace WorldRank.Infrastructure.Caching;

// Adapter: implements the Application-owned ICache port over ASP.NET's IMemoryCache.
// Swapping to Redis later = one new class implementing ICache; the services never change.
public class MemoryCacheStore : ICache
{
    private readonly IMemoryCache _cache;

    public MemoryCacheStore(IMemoryCache cache) => _cache = cache;

    public Task<T?> GetAsync<T>(string key, CancellationToken ct = default) =>
        Task.FromResult(_cache.TryGetValue(key, out T? value) ? value : default);

    public Task SetAsync<T>(string key, T value, TimeSpan ttl, CancellationToken ct = default)
    {
        _cache.Set(key, value, ttl);
        return Task.CompletedTask;
    }

    public Task RemoveAsync(string key, CancellationToken ct = default)
    {
        _cache.Remove(key);
        return Task.CompletedTask;
    }
}
