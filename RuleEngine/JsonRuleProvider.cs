using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Options;

namespace RateLimiter.Core;

public class JsonRuleProvider : IRuleProvider
{
    private readonly IOptionsMonitor<RateLimiterOptions> _options;

    public JsonRuleProvider(IOptionsMonitor<RateLimiterOptions> options)
    {
        _options = options;
    }

    public Task<IEnumerable<RateLimitRule>> GetRulesAsync()
    {
        var rules = _options.CurrentValue.Rules ?? new List<RateLimitRule>();
        return Task.FromResult(rules.AsEnumerable());
    }
}
