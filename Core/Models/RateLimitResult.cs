using System.Collections.Generic;

namespace RateLimiter.Core;

public class RateLimitResult
{
    public bool Allowed { get; set; }
    public long RemainingRequests { get; set; }
    public int RetryAfter { get; set; }
    public long Limit { get; set; }
    public Dictionary<string, string>? Headers { get; set; }
}
