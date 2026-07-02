using System;

namespace RateLimiter.Core;

public class RateLimitRequest
{
    public string? UserId { get; set; }
    public string? IPAddress { get; set; }
    public string? ClientId { get; set; }
    public string? Endpoint { get; set; }
    public DateTimeOffset Timestamp { get; set; } = DateTimeOffset.UtcNow;
}
