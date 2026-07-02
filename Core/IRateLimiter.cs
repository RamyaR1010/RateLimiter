using System.Threading.Tasks;

namespace RateLimiter.Core;

public interface IRateLimiter
{
    Task<RateLimitResult> IsAllowedAsync(RateLimitRequest request);
}
