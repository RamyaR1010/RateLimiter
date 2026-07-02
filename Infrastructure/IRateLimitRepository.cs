using System;
using System.Threading.Tasks;

namespace RateLimiter.Infrastructure;

public interface IRateLimitRepository
{
    Task<long> IncrementAsync(string key);
    Task SetExpiryAsync(string key, TimeSpan expiry);
    Task<long> GetAsync(string key);
}
