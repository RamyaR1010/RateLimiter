using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using RateLimiter.Core;
using RateLimiter.Infrastructure;

namespace RateLimiter.Algorithms;

/// <summary>
/// Token Bucket Rate Limiting Algorithm
/// - Allows burst traffic
/// - Recommended for most use cases
/// - Uses in-memory storage (single instance)
/// </summary>
public class TokenBucketStrategy : IRateLimitStrategy
{
    public string Name => "TokenBucket";

    private class BucketState 
    { 
        public double Tokens { get; set; }
        public DateTimeOffset LastRefill { get; set; }
    }

    private readonly ConcurrentDictionary<string, BucketState> _buckets = new();
    private readonly IRateLimitRepository _repository;
    private readonly ILogger<TokenBucketStrategy> _logger;

    public TokenBucketStrategy(IRateLimitRepository repository, ILogger<TokenBucketStrategy> logger)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public Task<RateLimitResult> ExecuteAsync(RateLimitRule rule, RateLimitRequest request)
    {
        if (rule == null) throw new ArgumentNullException(nameof(rule));
        if (request == null) throw new ArgumentNullException(nameof(request));

        var key = BuildKey(rule, request);
        var bucket = _buckets.GetOrAdd(key, k => new BucketState 
        { 
            Tokens = rule.Limit, 
            LastRefill = DateTimeOffset.UtcNow 
        });

        lock (bucket)
        {
            var now = DateTimeOffset.UtcNow;
            var elapsed = (now - bucket.LastRefill).TotalSeconds;
            var refillPerSecond = rule.Limit / Math.Max(1, rule.Window.TotalSeconds);
            var tokensToAdd = elapsed * refillPerSecond;
            bucket.Tokens = Math.Min(rule.Limit, bucket.Tokens + tokensToAdd);
            bucket.LastRefill = now;

            if (bucket.Tokens >= 1)
            {
                bucket.Tokens -= 1;
                var remaining = (long)Math.Floor(bucket.Tokens);

                _logger.LogDebug("Token bucket ALLOWED - Key: {Key}, Remaining: {Remaining}", key, remaining);

                return Task.FromResult(new RateLimitResult
                {
                    Allowed = true,
                    RemainingRequests = remaining,
                    Limit = rule.Limit,
                    RetryAfter = 0,
                    Headers = new Dictionary<string, string>
                    {
                        { "X-RateLimit-Limit", rule.Limit.ToString() },
                        { "X-RateLimit-Remaining", remaining.ToString() },
                        { "X-RateLimit-Retry-After", "0" }
                    }
                });
            }

            var retryAfter = (int)Math.Ceiling((1 - bucket.Tokens) / refillPerSecond);

            _logger.LogWarning("Token bucket BLOCKED - Key: {Key}, RetryAfter: {RetryAfter}s", key, retryAfter);

            return Task.FromResult(new RateLimitResult
            {
                Allowed = false,
                RemainingRequests = 0,
                Limit = rule.Limit,
                RetryAfter = retryAfter,
                Headers = new Dictionary<string, string>
                {
                    { "X-RateLimit-Limit", rule.Limit.ToString() },
                    { "X-RateLimit-Remaining", "0" },
                    { "X-RateLimit-Retry-After", retryAfter.ToString() }
                }
            });
        }
    }

    /// <summary>
    /// Builds the cache key based on rule property and request values
    /// </summary>
    private static string BuildKey(RateLimitRule rule, RateLimitRequest request)
    {
        var property = rule.Property?.ToLowerInvariant() ?? "default";
        return property switch
        {
            "user" => $"token_bucket:user:{request.UserId}",
            "ip" => $"token_bucket:ip:{request.IPAddress}",
            "client" => $"token_bucket:client:{request.ClientId}",
            _ => $"token_bucket:{property}:{request.Endpoint}"
        };
    }
}
