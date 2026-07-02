using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using RateLimiter.Core;
using RateLimiter.Infrastructure;

namespace RateLimiter.Algorithms;

public class SlidingWindowStrategy : IRateLimitStrategy
{
    public string Name => "SlidingWindow";

    // Simple in-memory sliding window log. Not for production at large scale.
    private readonly ConcurrentDictionary<string, List<DateTimeOffset>> _logs = new();

    public Task<RateLimitResult> ExecuteAsync(RateLimitRule rule, RateLimitRequest request)
    {
        var key = BuildKey(rule, request);
        var now = DateTimeOffset.UtcNow;
        var windowStart = now - rule.Window;

        var list = _logs.GetOrAdd(key, k => new List<DateTimeOffset>());
        lock (list)
        {
            // remove old entries
            list.RemoveAll(t => t <= windowStart);
            if (list.Count < rule.Limit)
            {
                list.Add(now);
                return Task.FromResult(new RateLimitResult
                {
                    Allowed = true,
                    RemainingRequests = rule.Limit - list.Count,
                    Limit = rule.Limit,
                    RetryAfter = 0,
                    Headers = new Dictionary<string, string>
                    {
                        { "X-RateLimit-Limit", rule.Limit.ToString() },
                        { "X-RateLimit-Remaining", (rule.Limit - list.Count).ToString() }
                    }
                });
            }

            var oldest = list.Min();
            var retryAfter = (int)Math.Ceiling((oldest + rule.Window - now).TotalSeconds);

            return Task.FromResult(new RateLimitResult
            {
                Allowed = false,
                RemainingRequests = 0,
                Limit = rule.Limit,
                RetryAfter = Math.Max(0, retryAfter),
                Headers = new Dictionary<string, string>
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
            "user" => $"sliding:user:{request.UserId}",
            "ip" => $"sliding:ip:{request.IPAddress}",
            "client" => $"sliding:client:{request.ClientId}",
            _ => $"sliding:{prop}:{request.Endpoint}"
        };
    }
}
