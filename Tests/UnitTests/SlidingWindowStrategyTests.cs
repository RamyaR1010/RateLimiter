using System;
using System.Threading.Tasks;
using FluentAssertions;
using RateLimiter.Algorithms;
using RateLimiter.Core;
using Xunit;

namespace RateLimiter.Tests.UnitTests;

public class SlidingWindowStrategyTests
{
    private readonly SlidingWindowStrategy _strategy;

    public SlidingWindowStrategyTests()
    {
        _strategy = new SlidingWindowStrategy();
    }

    [Fact]
    public async Task ExecuteAsync_FirstRequest_ShouldAllow()
    {
        var rule = new RateLimitRule
        {
            RuleId = "test_sliding",
            Property = "User",
            Limit = 5,
            Window = TimeSpan.FromSeconds(10),
            Algorithm = "SlidingWindow",
            Enabled = true
        };
        var request = new RateLimitRequest { UserId = "user123" };

        var result = await _strategy.ExecuteAsync(rule, request);

        result.Should().NotBeNull();
        result.Allowed.Should().BeTrue();
        result.Limit.Should().Be(5);
    }

    [Fact]
    public async Task ExecuteAsync_ExceedLimit_ShouldBlock()
    {
        var rule = new RateLimitRule
        {
            RuleId = "test_sliding",
            Property = "User",
            Limit = 2,
            Window = TimeSpan.FromSeconds(10),
            Algorithm = "SlidingWindow",
            Enabled = true
        };
        var request = new RateLimitRequest { UserId = "user789" };

        await _strategy.ExecuteAsync(rule, request);
        await _strategy.ExecuteAsync(rule, request);
        var resultExceeded = await _strategy.ExecuteAsync(rule, request);

        resultExceeded.Allowed.Should().BeFalse();
    }

    [Fact]
    public void Name_ShouldReturnSlidingWindow()
    {
        _strategy.Name.Should().Be("SlidingWindow");
    }

    [Fact]
    public async Task ExecuteAsync_DifferentUsers_ShouldHaveSeparateCounters()
    {
        var rule = new RateLimitRule
        {
            RuleId = "test_sliding",
            Property = "User",
            Limit = 2,
            Window = TimeSpan.FromSeconds(10),
            Algorithm = "SlidingWindow",
            Enabled = true
        };
        var request1 = new RateLimitRequest { UserId = "userA" };
        var request2 = new RateLimitRequest { UserId = "userB" };

        var resultA1 = await _strategy.ExecuteAsync(rule, request1);
        var resultA2 = await _strategy.ExecuteAsync(rule, request1);
        var resultB1 = await _strategy.ExecuteAsync(rule, request2);
        var resultB2 = await _strategy.ExecuteAsync(rule, request2);

        resultA1.Allowed.Should().BeTrue();
        resultA2.Allowed.Should().BeTrue();
        resultB1.Allowed.Should().BeTrue();
        resultB2.Allowed.Should().BeTrue();
    }

    [Fact]
    public async Task ExecuteAsync_ShouldPopulateHeaders()
    {
        var rule = new RateLimitRule
        {
            RuleId = "test_sliding",
            Property = "User",
            Limit = 5,
            Window = TimeSpan.FromSeconds(10),
            Algorithm = "SlidingWindow",
            Enabled = true
        };
        var request = new RateLimitRequest { UserId = "user_headers" };

        var result = await _strategy.ExecuteAsync(rule, request);

        result.Headers.Should().NotBeEmpty();
        result.Headers.Should().ContainKey("X-RateLimit-Limit");
    }
}
