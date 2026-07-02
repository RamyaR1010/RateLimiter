using System;
using System.Collections.Concurrent;
using System.Threading.Tasks;
using RateLimiter.Core;

namespace RateLimiter.Algorithms;

public class LeakyBucketStrategy : IRateLimitStrategy
{
    public string Name => "LeakyBucket";

    private class Bucket { public double Water; public DateTimeOffset LastLeak; }
    private readonly ConcurrentDictionary<string, Bucket> _buckets = new();

    public Task<RateLimitResult> ExecuteAsync(RateLimitRule rule, RateLimitRequest request)
    {
        var key = BuildKey(rule, request);
        var bucket = _buckets.GetOrAdd(key, k => new Bucket { Water = 0, LastLeak = DateTimeOffset.UtcNow });

        lock (bucket)
        {
            var now = DateTimeOffset.UtcNow;
            var elapsed = (now - bucket.LastLeak).TotalSeconds;
            var leakRate = rule.Limit / Math.Max(1, rule.Window.TotalSeconds);
            var leaked = elapsed * leakRate;
            bucket.Water = Math.Max(0, bucket.Water - leaked);
            bucket.LastLeak = now;

            if (bucket.Water + 1 <= rule.Limit)
            {
                bucket.Water += 1;
                return Task.FromResult(new RateLimitResult
                {
                    Allowed = true,
                    RemainingRequests = (long)Math.Floor(rule.Limit - bucket.Water),
                    Limit = rule.Limit,
                    RetryAfter = 0,
                    Headers = new System.Collections.Generic.Dictionary<string, string>
                    {
                        { "X-RateLimit-Limit", rule.Limit.ToString() },
                        { "X-RateLimit-Remaining", Math.Floor(rule.Limit - bucket.Water).ToString() }
                    }
                });
            }

            // estimate retry
            var retryAfter = (int)Math.Ceiling((bucket.Water + 1 - rule.Limit) / leakRate);
            return Task.FromResult(new RateLimitResult
            {
                Allowed = false,
                RemainingRequests = 0,
                Limit = rule.Limit,
                RetryAfter = Math.Max(0, retryAfter),
                Headers = new System.Collections.Generic.Dictionary<string, string>
                {
                    { "X-RateLimit-Limit", rule.Limit.ToString() },
                    { "X-RateLimit-Remaining", "0" }
                }
            });
        }
    }

    private static string BuildKey(RateLimitRule rule, RateLimitRequest request)
    {
        var prop = rule.Property?.ToLowerInvariant();
        return prop switch
        {
            "user" => $"leaky:user:{request.UserId}",
            "ip" => $"leaky:ip:{request.IPAddress}",
            "client" => $"leaky:client:{request.ClientId}",
            _ => $"leaky:{prop}:{request.Endpoint}"
        };
    }
}
