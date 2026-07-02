using System;
using System.Threading.Tasks;
using FluentAssertions;
using RateLimiter.Algorithms;
using RateLimiter.Core;
using RateLimiter.Infrastructure;
using Xunit;

namespace RateLimiter.Tests.UnitTests;

public class InMemoryRateLimitRepositoryTests
{
    private readonly InMemoryRateLimitRepository _repository;

    public InMemoryRateLimitRepositoryTests()
    {
        _repository = new InMemoryRateLimitRepository();
    }

    [Fact]
    public async Task IncrementAsync_NewKey_ShouldReturnOne()
    {
        // Act
        var result = await _repository.IncrementAsync("test:key:1");

        // Assert
        result.Should().Be(1);
    }

    [Fact]
    public async Task IncrementAsync_MultipleIncrements_ShouldIncrementCorrectly()
    {
        // Act
        var first = await _repository.IncrementAsync("test:key:2");
        var second = await _repository.IncrementAsync("test:key:2");
        var third = await _repository.IncrementAsync("test:key:2");

        // Assert
        first.Should().Be(1);
        second.Should().Be(2);
        third.Should().Be(3);
    }

    [Fact]
    public async Task SetExpiryAsync_ThenGetAsync_ShouldReturnZeroAfterExpiry()
    {
        // Arrange
        const string key = "test:key:expiry";
        await _repository.IncrementAsync(key);

        // Act - set very short expiry
        await _repository.SetExpiryAsync(key, TimeSpan.FromMilliseconds(100));

        // wait for expiry
        await Task.Delay(150);

        var result = await _repository.GetAsync(key);

        // Assert
        result.Should().Be(0);
    }

    [Fact]
    public async Task GetAsync_NonExistentKey_ShouldReturnZero()
    {
        // Act
        var result = await _repository.GetAsync("non:existent");

        // Assert
        result.Should().Be(0);
    }
}
