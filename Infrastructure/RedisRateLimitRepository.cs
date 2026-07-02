using System;
using System.Threading.Tasks;
using StackExchange.Redis;
using Microsoft.Extensions.Logging;
using RateLimiter.Infrastructure.Exceptions;
using RedisConnectionException = RateLimiter.Infrastructure.Exceptions.RedisConnectionException;

namespace RateLimiter.Infrastructure;

public class RedisRateLimitRepository : IRateLimitRepository
{
    private readonly IConnectionMultiplexer _redis;
    private readonly ILogger<RedisRateLimitRepository> _logger;
    private IDatabase? _db;

    public RedisRateLimitRepository(IConnectionMultiplexer redis, ILogger<RedisRateLimitRepository> logger)
    {
        _redis = redis ?? throw new ArgumentNullException(nameof(redis));
        _logger = logger;
    }

    private IDatabase Db => _db ??= _redis.GetDatabase();

    public async Task<long> IncrementAsync(string key)
    {
        try
        {
            var value = await Db.StringIncrementAsync(key);
            _logger.LogDebug("Incremented key {Key} to {Value}", key, value);
            return value;
        }
        catch (StackExchange.Redis.RedisConnectionException ex)
        {
            _logger.LogError(ex, "Redis connection error for key {Key}", key);
            throw new RedisConnectionException($"Failed to increment key {key}", ex);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error incrementing key {Key}", key);
            throw;
        }
    }

    public async Task SetExpiryAsync(string key, TimeSpan expiry)
    {
        try
        {
            await Db.KeyExpireAsync(key, expiry);
            _logger.LogDebug("Set expiry for key {Key} to {Expiry}", key, expiry);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to set expiry for key {Key}", key);
            throw;
        }
    }

    public async Task<long> GetAsync(string key)
    {
        try
        {
            var value = await Db.StringGetAsync(key);
            if (value.IsNull)
            {
                return 0;
            }
            return (long)value;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get value for key {Key}", key);
            throw;
        }
    }
}
