using System;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using RateLimiter.Algorithms;
using RateLimiter.Core;
using RateLimiter.Infrastructure;
using Xunit;

namespace RateLimiter.Tests.UnitTests;

public class FixedWindowStrategyTests
{
    private readonly FixedWindowStrategy _strategy;
    private readonly IRateLimitRepository _repository;
    private readonly Mock<ILogger<FixedWindowStrategy>> _mockLogger;

    public FixedWindowStrategyTests()
    {
        _repository = new InMemoryRateLimitRepository();
        _mockLogger = new Mock<ILogger<FixedWindowStrategy>>();
        _strategy = new FixedWindowStrategy(_repository, _mockLogger.Object);
    }

    [Fact]
    public async Task ExecuteAsync_FirstRequest_ShouldAllow()
    {
        // Arrange
        var rule = new RateLimitRule
        {
            RuleId = "test",
            Property = "User",
            Limit = 3,
            Window = TimeSpan.FromSeconds(60),
            Algorithm = "FixedWindow",
            Enabled = true
        };
        var request = new RateLimitRequest { UserId = "user123" };

        // Act
        var result = await _strategy.ExecuteAsync(rule, request);

        // Assert
        result.Allowed.Should().BeTrue();
        result.RemainingRequests.Should().Be(2);
        result.Limit.Should().Be(3);
    }

    [Fact]
    public async Task ExecuteAsync_ExceedLimit_ShouldBlock()
    {
        // Arrange
        var rule = new RateLimitRule
        {
            RuleId = "test",
            Property = "User",
            Limit = 2,
            Window = TimeSpan.FromSeconds(60),
            Algorithm = "FixedWindow",
            Enabled = true
        };
        var request = new RateLimitRequest { UserId = "user123" };

        // Act
        for (int i = 0; i < 2; i++)
        {
            await _strategy.ExecuteAsync(rule, request);
        }
        var result = await _strategy.ExecuteAsync(rule, request);

        // Assert
        result.Allowed.Should().BeFalse();
        result.RemainingRequests.Should().Be(0);
    }

    [Fact]
    public void Name_ShouldReturnFixedWindow()
    {
        // Act & Assert
        _strategy.Name.Should().Be("FixedWindow");
    }

    [Fact]
    public async Task ExecuteAsync_MultipleRequests_ShouldDecreaseRemaining()
    {
        // Arrange
        var rule = new RateLimitRule
        {
            RuleId = "test",
            Property = "User",
            Limit = 5,
            Window = TimeSpan.FromSeconds(60),
            Algorithm = "FixedWindow",
            Enabled = true
        };
        var request = new RateLimitRequest { UserId = "user456" };

        // Act & Assert
        var result1 = await _strategy.ExecuteAsync(rule, request);
        result1.RemainingRequests.Should().Be(4);

        var result2 = await _strategy.ExecuteAsync(rule, request);
        result2.RemainingRequests.Should().Be(3);

        var result3 = await _strategy.ExecuteAsync(rule, request);
        result3.RemainingRequests.Should().Be(2);
    }

    [Fact]
    public async Task ExecuteAsync_DifferentUsers_ShouldHaveSeparateCounters()
    {
        // Arrange
        var rule = new RateLimitRule
        {
            RuleId = "test",
            Property = "User",
            Limit = 2,
            Window = TimeSpan.FromSeconds(60),
            Algorithm = "FixedWindow",
            Enabled = true
        };
        var request1 = new RateLimitRequest { UserId = "userA" };
        var request2 = new RateLimitRequest { UserId = "userB" };

        // Act
        var resultA1 = await _strategy.ExecuteAsync(rule, request1);
        var resultA2 = await _strategy.ExecuteAsync(rule, request1);
        var resultB1 = await _strategy.ExecuteAsync(rule, request2);
        var resultB2 = await _strategy.ExecuteAsync(rule, request2);

        // Assert - both users should be allowed (separate counters)
        resultA1.Allowed.Should().BeTrue();
        resultA2.Allowed.Should().BeTrue();
        resultB1.Allowed.Should().BeTrue();
        resultB2.Allowed.Should().BeTrue();
    }

    [Fact]
    public async Task ExecuteAsync_ShouldPopulateHeaders()
    {
        // Arrange
        var rule = new RateLimitRule
        {
            RuleId = "test",
            Property = "User",
            Limit = 5,
            Window = TimeSpan.FromSeconds(60),
            Algorithm = "FixedWindow",
            Enabled = true
        };
        var request = new RateLimitRequest { UserId = "user_headers" };

        // Act
        var result = await _strategy.ExecuteAsync(rule, request);

        // Assert
        result.Headers.Should().NotBeEmpty();
        result.Headers.Should().ContainKey("X-RateLimit-Limit");
        result.Headers["X-RateLimit-Limit"].Should().Be("5");
        result.Headers.Should().ContainKey("X-RateLimit-Remaining");
        result.Headers.Should().ContainKey("X-RateLimit-Retry-After");
    }

    [Fact]
    public async Task ExecuteAsync_ByIPAddress_ShouldLimit()
    {
        // Arrange
        var rule = new RateLimitRule
        {
            RuleId = "test_ip",
            Property = "IP",
            Limit = 3,
            Window = TimeSpan.FromSeconds(60),
            Algorithm = "FixedWindow",
            Enabled = true
        };
        var request = new RateLimitRequest { IPAddress = "192.168.1.1" };

        // Act
        var result1 = await _strategy.ExecuteAsync(rule, request);
        var result2 = await _strategy.ExecuteAsync(rule, request);
        var result3 = await _strategy.ExecuteAsync(rule, request);
        var resultExceeded = await _strategy.ExecuteAsync(rule, request);

        // Assert
        result1.Allowed.Should().BeTrue();
        result2.Allowed.Should().BeTrue();
        result3.Allowed.Should().BeTrue();
        resultExceeded.Allowed.Should().BeFalse();
    }

    [Fact]
    public async Task ExecuteAsync_ByClientId_ShouldLimit()
    {
        // Arrange
        var rule = new RateLimitRule
        {
            RuleId = "test_client",
            Property = "ClientId",
            Limit = 2,
            Window = TimeSpan.FromSeconds(60),
            Algorithm = "FixedWindow",
            Enabled = true
        };
        var request = new RateLimitRequest { ClientId = "client_123" };

        // Act
        var result1 = await _strategy.ExecuteAsync(rule, request);
        var result2 = await _strategy.ExecuteAsync(rule, request);
        var resultExceeded = await _strategy.ExecuteAsync(rule, request);

        // Assert
        result1.Allowed.Should().BeTrue();
        result2.Allowed.Should().BeTrue();
        resultExceeded.Allowed.Should().BeFalse();
    }

    [Fact]
    public async Task ExecuteAsync_WithLargeLimit_ShouldNotBlock()
    {
        // Arrange
        var rule = new RateLimitRule
        {
            RuleId = "test",
            Property = "User",
            Limit = 1000,
            Window = TimeSpan.FromSeconds(60),
            Algorithm = "FixedWindow",
            Enabled = true
        };
        var request = new RateLimitRequest { UserId = "user_large" };

        // Act - make many requests
        var results = new Task<RateLimitResult>[100];
        for (int i = 0; i < 100; i++)
        {
            results[i] = _strategy.ExecuteAsync(rule, request);
        }
        var completedResults = await Task.WhenAll(results);

        // Assert - all should be allowed
        foreach (var result in completedResults)
        {
            result.Allowed.Should().BeTrue();
        }
    }

    [Fact]
    public async Task ExecuteAsync_ZeroLimit_ShouldBlock()
    {
        // Arrange
        var rule = new RateLimitRule
        {
            RuleId = "test",
            Property = "User",
            Limit = 0,
            Window = TimeSpan.FromSeconds(60),
            Algorithm = "FixedWindow",
            Enabled = true
        };
        var request = new RateLimitRequest { UserId = "user_zero" };

        // Act
        var result = await _strategy.ExecuteAsync(rule, request);

        // Assert
        result.Allowed.Should().BeFalse();
    }
}
