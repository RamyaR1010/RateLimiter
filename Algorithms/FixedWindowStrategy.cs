using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using RateLimiter.Core;
using RateLimiter.Infrastructure;

namespace RateLimiter.Algorithms;

/// <summary>
/// Fixed Window Rate Limiting Algorithm
/// - Simple counter that resets at fixed time boundaries
/// - Very fast but susceptible to boundary attacks
/// </summary>
public class FixedWindowStrategy : IRateLimitStrategy
{
    public string Name => "FixedWindow";

    private readonly IRateLimitRepository _repository;
    private readonly ILogger<FixedWindowStrategy> _logger;

    public FixedWindowStrategy(IRateLimitRepository repository, ILogger<FixedWindowStrategy> logger)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<RateLimitResult> ExecuteAsync(RateLimitRule rule, RateLimitRequest request)
    {
        if (rule == null) throw new ArgumentNullException(nameof(rule));
        if (request == null) throw new ArgumentNullException(nameof(request));

        var key = BuildKey(rule, request);

        try
        {
            var count = await _repository.IncrementAsync(key);
            await _repository.SetExpiryAsync(key, rule.Window);

            var allowed = count <= rule.Limit;
            var remaining = allowed ? rule.Limit - count : 0;
            var retryAfter = allowed ? 0 : (int)rule.Window.TotalSeconds;

            if (allowed)
            {
                _logger.LogDebug("Fixed window ALLOWED - Key: {Key}, Count: {Count}, Limit: {Limit}", key, count, rule.Limit);
            }
            else
            {
                _logger.LogWarning("Fixed window BLOCKED - Key: {Key}, Count: {Count}, Limit: {Limit}", key, count, rule.Limit);
            }

            return new RateLimitResult
            {
                Allowed = allowed,
                RemainingRequests = remaining,
                Limit = rule.Limit,
                RetryAfter = retryAfter,
                Headers = new Dictionary<string, string>
                {
                    { "X-RateLimit-Limit", rule.Limit.ToString() },
                    { "X-RateLimit-Remaining", remaining.ToString() },
                    { "X-RateLimit-Retry-After", retryAfter.ToString() }
                }
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in FixedWindowStrategy for key {Key}", key);
            throw;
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
            "user" => $"rate_limit:user:{request.UserId}",
            "ip" => $"rate_limit:ip:{request.IPAddress}",
            "client" => $"rate_limit:client:{request.ClientId}",
            _ => $"rate_limit:{property}:{request.Endpoint}"
        };
    }
}
