using System;
using System.Collections.Generic;
using System.Linq;

namespace RateLimiter.Core;

public class RateLimitStrategyFactory
{
    private readonly Dictionary<string, IRateLimitStrategy> _map;

    public RateLimitStrategyFactory(IEnumerable<IRateLimitStrategy> strategies)
    {
        _map = strategies.ToDictionary(s => s.Name, StringComparer.OrdinalIgnoreCase);
    }

    public IRateLimitStrategy? Get(string name)
    {
        if (string.IsNullOrEmpty(name)) return null;
        _map.TryGetValue(name, out var s);
        return s;
    }
}
