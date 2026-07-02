using System;

namespace RateLimiter.Infrastructure.Exceptions;

public class RedisConnectionException : Exception
{
    public RedisConnectionException(string message) : base(message) { }
    public RedisConnectionException(string message, Exception inner) : base(message, inner) { }
}
