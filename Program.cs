using Prometheus;
using RateLimiter.Algorithms;
using RateLimiter.Core;
using RateLimiter.Infrastructure;
using RateLimiter.Infrastructure.Logging;
using RateLimiter.Middleware;
using RateLimiter.Monitoring;
using Serilog;
using StackExchange.Redis;

SerilogConfiguration.ConfigureSerilog();

var builder = WebApplication.CreateBuilder(args);

// Add services to the container
builder.Services.AddControllers();
builder.Services.AddLogging(logging =>
{
    logging.ClearProviders();
    logging.AddSerilog(Log.Logger);
});

// Bind RateLimiter configuration
builder.Services.Configure<RateLimiterOptions>(builder.Configuration.GetSection("RateLimiter"));

// Add Redis connection
var redisEnabled = builder.Configuration.GetValue<bool>("Redis:Enabled");
var redisConnectionString = builder.Configuration.GetValue<string>("Redis:ConnectionString");

if (redisEnabled && !string.IsNullOrEmpty(redisConnectionString))
{
    var options = ConfigurationOptions.Parse(redisConnectionString);
    options.AbortOnConnectFail = builder.Configuration.GetValue<bool>("Redis:AbortOnConnectFail");
    var redis = ConnectionMultiplexer.Connect(options);

    builder.Services.AddSingleton<IConnectionMultiplexer>(redis);
    builder.Services.AddSingleton<IRateLimitRepository, RedisRateLimitRepository>();
    builder.Services.AddSingleton<IRateLimitStrategy, DistributedTokenBucketStrategy>();

    Log.Information("Redis enabled for rate limiting");
}
else
{
    // DI registrations - Infrastructure
    builder.Services.AddSingleton<IRateLimitRepository, InMemoryRateLimitRepository>();
}

builder.Services.AddSingleton<IRuleProvider, JsonRuleProvider>();
builder.Services.AddSingleton<MetricsService>();

// Register rate limiting strategies
builder.Services.AddSingleton<IRateLimitStrategy, TokenBucketStrategy>();
builder.Services.AddSingleton<IRateLimitStrategy, FixedWindowStrategy>();
builder.Services.AddSingleton<IRateLimitStrategy, SlidingWindowStrategy>();
builder.Services.AddSingleton<IRateLimitStrategy, LeakyBucketStrategy>();

// Register factory and rate limiter with decorator pattern
builder.Services.AddSingleton<RateLimitStrategyFactory>();
builder.Services.AddSingleton<DefaultRateLimiter>();
builder.Services.AddSingleton<IRateLimiter>(sp =>
    new LoggingRateLimiterDecorator(
        sp.GetRequiredService<DefaultRateLimiter>(),
        sp.GetRequiredService<ILogger<LoggingRateLimiterDecorator>>()
    )
);

var app = builder.Build();

// Configure HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    // Swagger/OpenAPI can be added here if needed
}

// Middleware order is CRITICAL
app.UseHttpsRedirection();
app.UseMiddleware<RateLimitingMiddleware>();
app.MapMetrics();
app.UseAuthorization();
app.MapControllers();

// Home endpoint - shows API info
app.MapGet("/", () => Results.Json(new
{
    message = "Rate Limiter API",
    status = "Running ✅",
    port = 5271,
    endpoints = new
    {
        test = "http://localhost:5271/api/test",
        adminRules = "http://localhost:5271/api/admin/rules",
        adminStats = "http://localhost:5271/api/admin/stats",
        metrics = "http://localhost:5271/metrics"
    },
    version = ".NET 10",
    framework = "ASP.NET Core"
}))
.WithName("Home")
.WithOpenApi()
.Produces(200);

app.Run();
