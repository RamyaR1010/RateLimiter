using System;

namespace RateLimiter.Core;

public class RateLimitRule
{
    public string? RuleId { get; set; }
    public string? Property { get; set; }
    public long Limit { get; set; }
    public TimeSpan Window { get; set; }
    public string? Algorithm { get; set; }
    public int Priority { get; set; }
    public bool Enabled { get; set; } = true;
}
