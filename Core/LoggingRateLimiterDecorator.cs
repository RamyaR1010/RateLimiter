using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

namespace RateLimiter.Core;

public class LoggingRateLimiterDecorator : IRateLimiter
{
    private readonly IRateLimiter _inner;
    private readonly ILogger<LoggingRateLimiterDecorator> _logger;

    public LoggingRateLimiterDecorator(IRateLimiter inner, ILogger<LoggingRateLimiterDecorator> logger)
    {
        _inner = inner;
        _logger = logger;
    }

    public async Task<RateLimitResult> IsAllowedAsync(RateLimitRequest request)
    {
        var result = await _inner.IsAllowedAsync(request);
        _logger.LogInformation("RateLimit decision: Allowed={Allowed} Remaining={Remaining} Limit={Limit} RetryAfter={RetryAfter}",
            result.Allowed, result.RemainingRequests, result.Limit, result.RetryAfter);
        return result;
    }
}
