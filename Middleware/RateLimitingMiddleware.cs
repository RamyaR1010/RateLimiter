using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using RateLimiter.Core;

namespace RateLimiter.Middleware;

/// <summary>
/// Rate Limiting Middleware - intercepts HTTP requests and enforces rate limits
/// </summary>
public class RateLimitingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RateLimitingMiddleware> _logger;
    private readonly IRateLimiter _rateLimiter;
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    public RateLimitingMiddleware(RequestDelegate next, ILogger<RateLimitingMiddleware> logger, IRateLimiter rateLimiter)
    {
        _next = next ?? throw new ArgumentNullException(nameof(next));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _rateLimiter = rateLimiter ?? throw new ArgumentNullException(nameof(rateLimiter));
    }

    /// <summary>
    /// Invokes the middleware to check rate limits
    /// </summary>
    public async Task InvokeAsync(HttpContext context)
    {
        if (context == null)
        {
            throw new ArgumentNullException(nameof(context));
        }

        // Extract request information
        var request = new RateLimitRequest
        {
            IPAddress = context.Connection.RemoteIpAddress?.ToString(),
            Endpoint = context.Request.Path.Value,
            ClientId = context.Request.Headers["X-Client-Id"].FirstOrDefault(),
            UserId = context.Request.Headers["X-User-Id"].FirstOrDefault() ?? context.User?.Identity?.Name
        };

        RateLimitResult result;
        try
        {
            result = await _rateLimiter.IsAllowedAsync(request);
            _logger.LogInformation(
                "Rate limit check - IP: {IP}, Path: {Path}, UserId: {UserId}, Allowed: {Allowed}",
                request.IPAddress, request.Endpoint, request.UserId, result.Allowed);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Rate limiter error; failing open to allow request");
            await _next(context);
            return;
        }

        // Add rate limit headers to response
        if (result.Headers != null && result.Headers.Count > 0)
        {
            foreach (var header in result.Headers)
            {
                context.Response.Headers[header.Key] = header.Value;
            }
        }

        // If request is allowed, proceed to next middleware
        if (result.Allowed)
        {
            await _next(context);
            return;
        }

        // Request blocked - return 429
        context.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        context.Response.ContentType = "application/json";
        context.Response.Headers["Retry-After"] = result.RetryAfter.ToString();

        var errorResponse = new { message = "Rate limit exceeded", retryAfter = result.RetryAfter };
        await context.Response.WriteAsJsonAsync(errorResponse, JsonOptions);
    }
}
