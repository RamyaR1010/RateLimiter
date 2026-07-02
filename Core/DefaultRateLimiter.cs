using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

namespace RateLimiter.Core;

/// <summary>
/// Default Rate Limiter implementation - selects rules and applies algorithms
/// </summary>
public class DefaultRateLimiter : IRateLimiter
{
    private readonly IRuleProvider _ruleProvider;
    private readonly RateLimitStrategyFactory _factory;
    private readonly ILogger<DefaultRateLimiter> _logger;

    public DefaultRateLimiter(
        IRuleProvider ruleProvider,
        RateLimitStrategyFactory factory,
        ILogger<DefaultRateLimiter> logger)
    {
        _ruleProvider = ruleProvider ?? throw new ArgumentNullException(nameof(ruleProvider));
        _factory = factory ?? throw new ArgumentNullException(nameof(factory));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Checks if a request is allowed based on rate limiting rules
    /// </summary>
    public async Task<RateLimitResult> IsAllowedAsync(RateLimitRequest request)
    {
        if (request == null)
        {
            throw new ArgumentNullException(nameof(request));
        }

        try
        {
            // Get all enabled rules, ordered by priority (lower = higher priority)
            var rules = await _ruleProvider.GetRulesAsync();
            var applicableRules = rules
                .Where(r => r.Enabled)
                .OrderBy(r => r.Priority)
                .ToList();

            if (!applicableRules.Any())
            {
                _logger.LogWarning("No rate limiting rules found - allowing request");
                return new RateLimitResult 
                { 
                    Allowed = true, 
                    RemainingRequests = long.MaxValue, 
                    Limit = long.MaxValue 
                };
            }

            // Find first matching rule and execute it
            foreach (var rule in applicableRules)
            {
                if (!IsRuleApplicable(rule, request))
                {
                    continue;
                }

                _logger.LogDebug("Applying rule {RuleId} with algorithm {Algorithm}", rule.RuleId, rule.Algorithm);

                var algorithm = rule.Algorithm ?? "TokenBucket";
                var strategy = _factory.Get(algorithm) ?? _factory.Get("TokenBucket");

                if (strategy == null)
                {
                    _logger.LogError("No strategy found for algorithm {Algorithm}; failing open", algorithm);
                    return new RateLimitResult 
                    { 
                        Allowed = true, 
                        RemainingRequests = long.MaxValue, 
                        Limit = long.MaxValue 
                    };
                }

                return await strategy.ExecuteAsync(rule, request);
            }

            // No matching rule - allow request
            _logger.LogInformation("No matching rate limit rule found - allowing request");
            return new RateLimitResult 
            { 
                Allowed = true, 
                RemainingRequests = long.MaxValue, 
                Limit = long.MaxValue 
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in rate limiter; failing open");
            return new RateLimitResult 
            { 
                Allowed = true, 
                RemainingRequests = long.MaxValue, 
                Limit = long.MaxValue 
            };
        }
    }

    /// <summary>
    /// Determines if a rule applies to a request
    /// </summary>
    private static bool IsRuleApplicable(RateLimitRule rule, RateLimitRequest request)
    {
        var property = rule.Property?.ToLowerInvariant();
        return property switch
        {
            "user" => !string.IsNullOrEmpty(request.UserId),
            "ip" => !string.IsNullOrEmpty(request.IPAddress),
            "client" => !string.IsNullOrEmpty(request.ClientId),
            _ => true
        };
    }
}
