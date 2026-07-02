using System;
using System.Collections.Concurrent;
using System.Threading.Tasks;

namespace RateLimiter.Infrastructure;

public class InMemoryRateLimitRepository : IRateLimitRepository
{
    private readonly ConcurrentDictionary<string, (long Count, DateTimeOffset? Expiry)> _counters = new();

    public Task<long> IncrementAsync(string key)
    {
        var now = DateTimeOffset.UtcNow;
        var entry = _counters.AddOrUpdate(key,
            k => (1, null),
            (k, old) =>
            {
                if (old.Expiry.HasValue && old.Expiry.Value <= now)
                {
                    return (1, null);
                }
                return (old.Count + 1, old.Expiry);
            });

        return Task.FromResult(entry.Count);
    }

    public Task SetExpiryAsync(string key, TimeSpan expiry)
    {
        _counters.AddOrUpdate(key,
            k => (0, DateTimeOffset.UtcNow.Add(expiry)),
            (k, old) => (old.Count, DateTimeOffset.UtcNow.Add(expiry)));

        return Task.CompletedTask;
    }

    public Task<long> GetAsync(string key)
    {
        if (_counters.TryGetValue(key, out var v))
        {
            if (v.Expiry.HasValue && v.Expiry.Value <= DateTimeOffset.UtcNow)
            {
                return Task.FromResult(0L);
            }
            return Task.FromResult(v.Count);
        }
        return Task.FromResult(0L);
    }
}
