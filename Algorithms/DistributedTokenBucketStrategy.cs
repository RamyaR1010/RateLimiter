using System;
using System.Threading.Tasks;
using StackExchange.Redis;
using RateLimiter.Core;

namespace RateLimiter.Algorithms;

/// <summary>
/// Distributed token bucket strategy using Redis Lua scripts for atomic operations.
/// Guarantees atomicity across multiple instances.
/// </summary>
public class DistributedTokenBucketStrategy : IRateLimitStrategy
{
    public string Name => "DistributedTokenBucket";

    private readonly IConnectionMultiplexer _redis;
    private const string LuaScript = @"
local key = KEYS[1]
local limit = tonumber(ARGV[1])
local window = tonumber(ARGV[2])
local now = tonumber(ARGV[3])

local data = redis.call('GET', key)
local state
if data == false then
    state = {tokens = limit, last_refill = now}
else
    state = cjson.decode(data)
end

local elapsed = now - state.last_refill
local refill_rate = limit / window
local refill = math.floor(elapsed * refill_rate)
state.tokens = math.min(limit, state.tokens + refill)
state.last_refill = now

if state.tokens >= 1 then
    state.tokens = state.tokens - 1
    redis.call('SET', key, cjson.encode(state), 'EX', window)
    return {1, math.floor(state.tokens), 0}
else
    redis.call('SET', key, cjson.encode(state), 'EX', window)
    local retry = math.ceil((1 - state.tokens) / refill_rate)
    return {0, 0, retry}
end
    ";

    public DistributedTokenBucketStrategy(IConnectionMultiplexer redis)
    {
        _redis = redis ?? throw new ArgumentNullException(nameof(redis));
    }

    public async Task<RateLimitResult> ExecuteAsync(RateLimitRule rule, RateLimitRequest request)
    {
        var key = BuildKey(rule, request);
        var db = _redis.GetDatabase();
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() / 1000.0;

        var result = await db.ScriptEvaluateAsync(
            LuaScript,
            new RedisKey[] { key },
            new RedisValue[] { rule.Limit, rule.Window.TotalSeconds, now });

        var resultArray = (long[])result!;
        var allowed = resultArray[0] == 1;
        var remaining = resultArray[1];
        var retryAfter = (int)resultArray[2];

        return new RateLimitResult
        {
            Allowed = allowed,
            RemainingRequests = remaining,
            Limit = rule.Limit,
            RetryAfter = retryAfter,
            Headers = new System.Collections.Generic.Dictionary<string, string>
            {
                { "X-RateLimit-Limit", rule.Limit.ToString() },
                { "X-RateLimit-Remaining", remaining.ToString() }
            }
        };
    }

    private static string BuildKey(RateLimitRule rule, RateLimitRequest request)
    {
        var prop = rule.Property?.ToLowerInvariant();
        return prop switch
        {
            "user" => $"dist_token_bucket:user:{request.UserId}",
            "ip" => $"dist_token_bucket:ip:{request.IPAddress}",
            "client" => $"dist_token_bucket:client:{request.ClientId}",
            _ => $"dist_token_bucket:{prop}:{request.Endpoint}"
        };
    }
}

