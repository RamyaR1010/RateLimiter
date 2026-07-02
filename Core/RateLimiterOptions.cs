using System.Collections.Generic;

namespace RateLimiter.Core;

/// <summary>
/// Configuration options for the rate limiter
/// Designed to be loaded from appsettings.json
/// </summary>
public class RateLimiterOptions
{
    /// <summary>
    /// Default algorithm to use when not specified in a rule
    /// </summary>
    public string? DefaultAlgorithm { get; set; } = "TokenBucket";

    /// <summary>
    /// List of rate limiting rules
    /// </summary>
    public List<RateLimitRule>? Rules { get; set; } = new();
}
