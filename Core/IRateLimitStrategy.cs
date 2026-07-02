using System.Threading.Tasks;

namespace RateLimiter.Core;

public interface IRateLimitStrategy
{
    /// <summary>
    /// Logical name of the strategy (e.g. "TokenBucket", "FixedWindow"). Used by factory selection.
    /// </summary>
    string Name { get; }

    Task<RateLimitResult> ExecuteAsync(RateLimitRule rule, RateLimitRequest request);
}
