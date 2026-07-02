using System.Collections.Generic;
using System.Threading.Tasks;

namespace RateLimiter.Core;

public interface IRuleProvider
{
    Task<IEnumerable<RateLimitRule>> GetRulesAsync();
}
