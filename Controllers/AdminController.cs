using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using RateLimiter.Core;
using RateLimiter.Monitoring;

namespace RateLimiter.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AdminController : ControllerBase
{
    private readonly IOptionsMonitor<RateLimiterOptions> _optionsMonitor;
    private readonly MetricsService _metricsService;

    public AdminController(IOptionsMonitor<RateLimiterOptions> optionsMonitor, MetricsService metricsService)
    {
        _optionsMonitor = optionsMonitor;
        _metricsService = metricsService;
    }

    [HttpGet("rules")]
    public IActionResult GetRules()
    {
        var rules = _optionsMonitor.CurrentValue.Rules ?? new List<RateLimitRule>();
        return Ok(new { rules = rules, totalRules = rules.Count });
    }

    [HttpGet("rules/{ruleId}")]
    public IActionResult GetRule(string ruleId)
    {
        var rules = _optionsMonitor.CurrentValue.Rules ?? new List<RateLimitRule>();
        var rule = rules.FirstOrDefault(r => r.RuleId == ruleId);

        if (rule == null)
        {
            return NotFound(new { message = "Rule not found" });
        }

        return Ok(rule);
    }

    [HttpPost("rules")]
    public IActionResult CreateRule([FromBody] RateLimitRule rule)
    {
        if (string.IsNullOrWhiteSpace(rule.RuleId))
        {
            return BadRequest(new { message = "RuleId is required" });
        }

        var rules = _optionsMonitor.CurrentValue.Rules ?? new List<RateLimitRule>();
        if (rules.Any(r => r.RuleId == rule.RuleId))
        {
            return BadRequest(new { message = "Rule with this ID already exists" });
        }

        rules.Add(rule);
        return CreatedAtAction(nameof(GetRule), new { ruleId = rule.RuleId }, rule);
    }

    [HttpPut("rules/{ruleId}")]
    public IActionResult UpdateRule(string ruleId, [FromBody] RateLimitRule updatedRule)
    {
        var rules = _optionsMonitor.CurrentValue.Rules ?? new List<RateLimitRule>();
        var rule = rules.FirstOrDefault(r => r.RuleId == ruleId);

        if (rule == null)
        {
            return NotFound(new { message = "Rule not found" });
        }

        rule.Property = updatedRule.Property ?? rule.Property;
        rule.Limit = updatedRule.Limit > 0 ? updatedRule.Limit : rule.Limit;
        rule.Window = updatedRule.Window != TimeSpan.Zero ? updatedRule.Window : rule.Window;
        rule.Algorithm = updatedRule.Algorithm ?? rule.Algorithm;
        rule.Priority = updatedRule.Priority >= 0 ? updatedRule.Priority : rule.Priority;
        rule.Enabled = updatedRule.Enabled;

        return Ok(new { message = "Rule updated", rule });
    }

    [HttpDelete("rules/{ruleId}")]
    public IActionResult DeleteRule(string ruleId)
    {
        var rules = _optionsMonitor.CurrentValue.Rules ?? new List<RateLimitRule>();
        var rule = rules.FirstOrDefault(r => r.RuleId == ruleId);

        if (rule == null)
        {
            return NotFound(new { message = "Rule not found" });
        }

        rules.Remove(rule);
        return Ok(new { message = "Rule deleted" });
    }

    [HttpGet("metrics")]
    public IActionResult GetMetrics()
    {
        return Ok(new
        {
            message = "Metrics available at /metrics",
            endpoints = new
            {
                prometheus = "/metrics",
                ratelimit_rules = "/api/admin/rules"
            }
        });
    }
}
